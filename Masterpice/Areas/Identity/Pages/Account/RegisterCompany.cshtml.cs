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
[RequestSizeLimit(CompanyDocuments.RequestLimit)]
public class RegisterCompanyModel : PageModel
{
    private const string CompanyRole = "Company";
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _users;
    private readonly IWebHostEnvironment _environment;
    private readonly CompanyDocuments _documents;

    public RegisterCompanyModel(ApplicationDbContext context, UserManager<IdentityUser> users,
        IWebHostEnvironment environment, CompanyDocuments documents)
    {
        _context = context;
        _users = users;
        _environment = environment;
        _documents = documents;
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
        [Required(ErrorMessage = "يرجى تعبئة هذا الحقل.")]
        [StringLength(1200, ErrorMessage = "النص يتجاوز الطول المسموح.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "أدخل البريد الإلكتروني.")]
        [EmailAddress(ErrorMessage = "أدخل بريدًا إلكترونيًا صالحًا.")]
        [StringLength(256, ErrorMessage = "البريد الإلكتروني طويل جدًا.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "أرفق السجل التجاري الرسمي بصيغة PDF.")]
        public IFormFile? CommercialRegister { get; set; }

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
        var request = await _context.CompanyRegistrationRequests.SingleOrDefaultAsync(row => row.NormalizedEmail == key);
        // A request that is still waiting with its document stays as it is. A rejected request, one sent without the
        // document, or an approved one whose account no longer exists is replaced and returns to review.
        if (request is not { ApprovedAt: null, PasswordHash: not null, CommercialRegisterFile: not null })
        {
            var candidate = new IdentityUser { Email = email, UserName = email };
            foreach (var validator in _users.PasswordValidators)
            {
                var result = await validator.ValidateAsync(_users, candidate, Input.Password);
                foreach (var error in result.Errors) ModelState.AddModelError("Input.Password", error.Description);
            }
            if (!ModelState.IsValid) return Page();
            CompanyDocuments.PendingDocument register;
            try { register = await _documents.Write(Input.CommercialRegister!, HttpContext.RequestAborted); }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("Input.CommercialRegister", error.Message);
                return Page();
            }
            using var document = register;
            var replaced = _documents.Locate(request?.CommercialRegisterFile);
            if (request == null)
            {
                request = new CompanyRegistrationRequest { NormalizedEmail = key };
                _context.CompanyRegistrationRequests.Add(request);
            }
            request.Email = email;
            request.CompanyName = Input.CompanyName.Trim();
            request.Industry = Input.Industry?.Trim();
            request.Address = Input.Address?.Trim();
            request.Phone = Input.Phone?.Trim();
            request.Description = Input.Description?.Trim();
            request.CommercialRegisterFile = document.File;
            request.CommercialRegisterName = document.DisplayName;
            request.CommercialRegisterSize = document.Size;
            request.PasswordHash = _users.PasswordHasher.HashPassword(candidate, Input.Password);
            request.RequestedAt = DateTime.UtcNow;
            request.ApprovedAt = null;
            try
            {
                await _context.SaveChangesAsync();
                document.Commit();
                if (replaced != null)
                {
                    try { System.IO.File.Delete(replaced); }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
                }
            }
            catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 }) { }
        }
        TempData["CompanyRequestSent"] = true;
        return RedirectToPage();
    }
}
