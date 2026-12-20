using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _users;
    private readonly SignInManager<IdentityUser> _signIn;
    private readonly IEmailSender<IdentityUser> _emailSender;

    public RegisterModel(ApplicationDbContext context, UserManager<IdentityUser> users,
        SignInManager<IdentityUser> signIn, IEmailSender<IdentityUser> emailSender)
    {
        _context = context;
        _users = users;
        _signIn = signIn;
        _emailSender = emailSender;
    }

    [BindProperty]
    public PersonalRegistrationInput Input { get; set; } = new();

    public class PersonalRegistrationInput
    {
        [Required(ErrorMessage = "أدخل اسمك الكامل.")]
        [StringLength(120, ErrorMessage = "الاسم لازم يكون 120 حرف أو أقل.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "أدخل اسم المستخدم.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "أدخل البريد الإلكتروني.")]
        [EmailAddress(ErrorMessage = "أدخل بريدًا إلكترونيًا صالحًا.")]
        [StringLength(256, ErrorMessage = "البريد الإلكتروني طويل جدًا.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "أدخل كلمة المرور.")]
        [StringLength(100, ErrorMessage = "كلمة المرور لازم تكون 100 حرف أو أقل.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "أكّد كلمة المرور.")]
        [Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Start", "SaeiAccess", new { area = "" });
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var username = MemberHandles.Normalize(Input.Username);
        if (!MemberHandles.IsValid(username))
        {
            ModelState.AddModelError("Input.Username", MemberHandles.InvalidMessage);
            return Page();
        }

        var destination = Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Action("Start", "SaeiAccess", new { area = "" })!;
        var email = Input.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email };

        await using (var transaction = await _context.Database.BeginTransactionAsync())
        {
            var cancellation = HttpContext.RequestAborted;
            if (!await MemberHandles.TryLock(_context, cancellation))
            {
                ModelState.AddModelError(string.Empty, "التسجيل مشغول حاليًا. حاول مرة ثانية.");
                return Page();
            }

            if (await MemberHandles.IsTaken(_context, username, null, cancellation))
            {
                ModelState.AddModelError("Input.Username", MemberHandles.TakenMessage);
                return Page();
            }

            IdentityResult created;
            try
            {
                created = await _users.CreateAsync(user, Input.Password);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                ModelState.AddModelError("Input.Email", "هذا البريد مستخدم في حساب موجود.");
                return Page();
            }

            if (!created.Succeeded)
            {
                foreach (var error in created.Errors)
                {
                    if (error.Code is "DuplicateUserName" or "DuplicateEmail")
                    {
                        ModelState.AddModelError("Input.Email", "هذا البريد مستخدم في حساب موجود.");
                    }
                    else if (error.Code.StartsWith("Password", StringComparison.Ordinal))
                    {
                        ModelState.AddModelError("Input.Password", error.Description);
                    }
                    else
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }

                return Page();
            }

            var name = new Claim(SaeiPageAccess.DisplayNameClaim, Input.FullName.Trim());
            var nameSaved = await _users.AddClaimsAsync(user, [name, new Claim(MemberHandles.ClaimType, username)]);
            if (!nameSaved.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "تعذّر حفظ الحساب حاليًا. حاول مرة ثانية.");
                return Page();
            }

            await transaction.CommitAsync();
        }

        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var confirmationLink = Url.Page("./ConfirmEmail", null, new
        {
            userId = user.Id,
            code,
            returnUrl = destination
        }, Request.Scheme)!;
        await _emailSender.SendConfirmationLinkAsync(user, email, HtmlEncoder.Default.Encode(confirmationLink));

        if (_users.Options.SignIn.RequireConfirmedAccount)
        {
            return RedirectToPage("./RegisterConfirmation", new { email, returnUrl = destination });
        }

        await _signIn.SignInAsync(user, isPersistent: false);
        return LocalRedirect(destination);
    }
}
