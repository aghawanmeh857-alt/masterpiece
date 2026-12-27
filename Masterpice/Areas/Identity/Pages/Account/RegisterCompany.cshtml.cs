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
    private readonly IWebHostEnvironment _environment;

    public RegisterCompanyModel(ApplicationDbContext context, UserManager<IdentityUser> users,
        IWebHostEnvironment environment)
    {
        _context = context;
        _users = users;
        _environment = environment;
    }

    [BindProperty]
    public CompanyRegistrationInput Input { get; set; } = new();

    public class CompanyRegistrationInput
    {
        [Required(ErrorMessage = "أدخل اسم الشركة.")]
        [StringLength(200, ErrorMessage = "اسم الشركة لازم يكون 200 حرف أو أقل.")]
        public string CompanyName { get; set; } = string.Empty;
        [Required(ErrorMessage = "يرجى تعبئة هذا الحقل.")]
        [StringLength(80, ErrorMessage = "النص يتجاوز الطول المسموح.")]
        public string? Industry { get; set; }
        [Required(ErrorMessage = "يرجى تعبئة هذا الحقل.")]
        [StringLength(100, ErrorMessage = "النص يتجاوز الطول المسموح.")]
        public string? Address { get; set; }
        [Required(ErrorMessage = "يرجى تعبئة هذا الحقل.")]
        [RegularExpression(@"[+0-9 ()-]{7,30}", ErrorMessage = "أدخل رقم هاتف صحيحًا.")]
        [StringLength(30, ErrorMessage = "النص يتجاوز الطول المسموح.")]
        public string? Phone { get; set; }
        [RegularExpression(@"https?://[^\s/]+\S*", ErrorMessage = "أدخل رابطًا يبدأ بـ https:// أو http://.")]
        [StringLength(240, ErrorMessage = "النص يتجاوز الطول المسموح.")]
        public string? WebsiteUrl { get; set; }
        [Required(ErrorMessage = "يرجى تعبئة هذا الحقل.")]
        [StringLength(120, ErrorMessage = "النص يتجاوز الطول المسموح.")]
        public string? ContactPerson { get; set; }
        [Required(ErrorMessage = "يرجى تعبئة هذا الحقل.")]
        [StringLength(1200, ErrorMessage = "النص يتجاوز الطول المسموح.")]
        public string? Description { get; set; }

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

        var email = Input.Email.Trim();
        var existing = await _users.FindByNameAsync(email);
        if (existing != null)
        {
            if (_environment.IsDevelopment() && !existing.EmailConfirmed &&
                await _users.IsInRoleAsync(existing, "Company") &&
                await _users.CheckPasswordAsync(existing, Input.Password))
                return RedirectToPage("./RegisterConfirmation", new { email, returnUrl = Url.Content("~/saei/company/dashboard.html") });

            ModelState.AddModelError("Input.Email", "هذا البريد مستخدم في حساب موجود.");
            return Page();
        }

        var key = _users.NormalizeEmail(email)!;
        if (!await _context.CompanyRegistrationRequests.AnyAsync(request => request.NormalizedEmail == key))
        {
            var candidate = new IdentityUser { Email = email, UserName = email };
            foreach (var validator in _users.PasswordValidators)
            {
                var result = await validator.ValidateAsync(_users, candidate, Input.Password);
                foreach (var error in result.Errors) ModelState.AddModelError("Input.Password", error.Description);
            }
            if (!ModelState.IsValid) return Page();
            _context.CompanyRegistrationRequests.Add(new CompanyRegistrationRequest
            {
                Email = email,
                NormalizedEmail = key,
                CompanyName = Input.CompanyName.Trim(),
                Industry = Input.Industry?.Trim(),
                Address = Input.Address?.Trim(),
                Phone = Input.Phone?.Trim(),
                WebsiteUrl = Input.WebsiteUrl?.Trim(),
                ContactPerson = Input.ContactPerson?.Trim(),
                Description = Input.Description?.Trim(),
                PasswordHash = _users.PasswordHasher.HashPassword(candidate, Input.Password),
                RequestedAt = DateTime.UtcNow
            });
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 }) { }
        }
        TempData["CompanyRequestSent"] = true;
        return RedirectToPage();
    }
}
