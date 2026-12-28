using System.ComponentModel.DataAnnotations;
using Masterpice.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Masterpice.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class ResendEmailConfirmationModel(UserManager<IdentityUser> users, ConfirmationMail mail, IEmailSender sender) : PageModel
{
    [BindProperty]
    public ResendInput Input { get; set; } = new();

    public bool Requested { get; private set; }

    public sealed class ResendInput
    {
        [Required(ErrorMessage = "أدخل بريدك الإلكتروني.")]
        [EmailAddress(ErrorMessage = "أدخل بريدًا إلكترونيًا صحيحًا.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }

    public void OnGet(string? email) => Input.Email = email ?? string.Empty;

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        if (sender is not AccountMail)
        {
            ModelState.AddModelError(string.Empty, "خدمة إرسال البريد غير مفعّلة حاليًا. حاول مرة أخرى لاحقًا.");
            return Page();
        }

        var user = await users.FindByEmailAsync(Input.Email.Trim());
        if (user is not null && !await users.IsEmailConfirmedAsync(user))
        {
            await mail.Send(user, code => Url.Page("./ConfirmEmail", null, new
            {
                userId = user.Id,
                code,
                returnUrl = Url.Action("Start", "SaeiAccess", new { area = "" })
            }, Request.Scheme));
        }

        // The same answer for every address, so it does not reveal which accounts exist.
        Requested = true;
        return Page();
    }
}
