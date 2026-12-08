using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterCompanyModel : PageModel
{
    private const string CompanyRole = "Company";
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly IEmailSender<IdentityUser> _emailSender;

    public RegisterCompanyModel(ApplicationDbContext context, UserManager<IdentityUser> users,
        RoleManager<IdentityRole> roles, IEmailSender<IdentityUser> emailSender)
    {
        _context = context;
        _users = users;
        _roles = roles;
        _emailSender = emailSender;
    }

    [BindProperty]
    public CompanyRegistrationInput Input { get; set; } = new();

    public class CompanyRegistrationInput
    {
        [Required(ErrorMessage = "أدخل اسم الشركة.")]
        [StringLength(200, ErrorMessage = "اسم الشركة لازم يكون 200 حرف أو أقل.")]
        public string CompanyName { get; set; } = string.Empty;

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

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Start", "SaeiAccess", new { area = "" });
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Start", "SaeiAccess", new { area = "" });
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!await EnsureCompanyRoleAsync())
        {
            ModelState.AddModelError(string.Empty, "تعذّر تجهيز حساب الشركة حاليًا. حاول مرة ثانية.");
            return Page();
        }

        var email = Input.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email };
        await using (var transaction = await _context.Database.BeginTransactionAsync())
        {
            IdentityResult created;
            try
            {
                created = await _users.CreateAsync(user, Input.Password);
            }
            catch (DbUpdateException exception) when (IsDuplicateKey(exception))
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

            var assigned = await _users.AddToRoleAsync(user, CompanyRole);
            if (!assigned.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "تعذّر تجهيز حساب الشركة حاليًا. حاول مرة ثانية.");
                return Page();
            }

            _context.Companies.Add(new Company
            {
                Name = Input.CompanyName.Trim(),
                Email = email,
                OwnerUserId = user.Id
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        var dashboard = Url.Content("~/saei/company/dashboard.html");
        var theme = Request.Query["theme"].ToString();
        if (theme is "light" or "dark")
        {
            dashboard = QueryHelpers.AddQueryString(dashboard, "theme", theme);
        }

        var returnUrl = Url.Action("Start", "SaeiAccess", new { area = "", next = dashboard });
        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var confirmationLink = Url.Page("./ConfirmEmail", null, new { userId = user.Id, code, returnUrl }, Request.Scheme)!;
        await _emailSender.SendConfirmationLinkAsync(user, email, HtmlEncoder.Default.Encode(confirmationLink));

        return RedirectToPage("./RegisterConfirmation", new { email, returnUrl });
    }

    private async Task<bool> EnsureCompanyRoleAsync()
    {
        if (await _roles.RoleExistsAsync(CompanyRole))
        {
            return true;
        }

        var role = new IdentityRole(CompanyRole);
        try
        {
            var added = await _roles.CreateAsync(role);
            return added.Succeeded || await _roles.RoleExistsAsync(CompanyRole);
        }
        catch (DbUpdateException exception) when (IsDuplicateKey(exception))
        {
            _context.Entry(role).State = EntityState.Detached;
            return await _roles.RoleExistsAsync(CompanyRole);
        }
    }

    private static bool IsDuplicateKey(DbUpdateException exception)
    {
        return exception.InnerException is SqlException { Number: 2601 or 2627 };
    }
}
