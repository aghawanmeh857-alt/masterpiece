using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Masterpice.Areas.Identity.Pages.Account;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ResetPasswordModel(UserManager<IdentityUser> users) : PageModel
{
    [BindProperty]
    public ResetInput Input { get; set; } = new();

    public bool HasCode => !string.IsNullOrEmpty(Input.Code);

    public sealed class ResetInput
    {
        [Required(ErrorMessage = "أدخل بريدك الإلكتروني.")]
        [EmailAddress(ErrorMessage = "أدخل بريدًا إلكترونيًا صحيحًا.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "أدخل كلمة المرور.")]
        [StringLength(100, ErrorMessage = "كلمة المرور لازم تكون 100 حرف أو أقل.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "أكّد كلمة المرور.")]
        [Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        public string? Code { get; set; }
    }

    public void OnGet(string? code) => Input.Code = code;

    public async Task<IActionResult> OnPostAsync()
    {
        if (!HasCode || !ModelState.IsValid) return Page();

        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Input.Code!)); }
        catch (FormatException) { token = string.Empty; }

        var account = await users.FindByEmailAsync(Input.Email.Trim());
        // Unknown addresses get the same answer as a link that belongs to another account.
        var result = account is null
            ? IdentityResult.Failed(new IdentityErrorDescriber().InvalidToken())
            : await users.ResetPasswordAsync(account, token, Input.Password);
        if (result.Succeeded) return RedirectToPage("./ResetPasswordConfirmation");

        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Code.StartsWith("Password", StringComparison.Ordinal) ? "Input.Password" : string.Empty, error.Description);
        return Page();
    }
}
