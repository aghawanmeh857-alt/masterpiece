using Masterpice.Data;
using Masterpice.Models;
using Masterpice.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CompanyRequestsController(ApplicationDbContext db, UserManager<IdentityUser> users,
    RoleManager<IdentityRole> roles, ConfirmationMail confirmation, CompanyDocuments documents) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) => View(await db.CompanyRegistrationRequests
        .AsNoTracking().OrderBy(x => x.ApprovedAt.HasValue).ThenByDescending(x => x.RequestedAt)
        .Select(x => new CompanyRequestRow(x.Id, x.CompanyName, x.Email, x.RequestedAt, x.ApprovedAt, x.ApprovedAt == null && x.PasswordHash == null, x.CommercialRegisterFile != null))
        .ToListAsync(cancellation));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellation)
    {
        // The password hash never leaves the query; only the pending state derived from it does.
        var row = await db.CompanyRegistrationRequests.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new CompanyRequestDetails(x.Id, x.CompanyName, x.Email, x.Industry, x.Address, x.Phone, x.WebsiteUrl,
                x.ContactPerson, x.Description, x.RequestedAt, x.ApprovedAt, x.ApprovedAt == null && x.PasswordHash == null,
                x.CommercialRegisterFile, x.CommercialRegisterName, x.CommercialRegisterSize))
            .SingleOrDefaultAsync(cancellation);
        if (row == null) return NotFound();
        ViewData["DocumentAvailable"] = documents.Locate(row.DocumentFile) != null;
        return View(row);
    }

    [HttpGet]
    public async Task<IActionResult> Document(int id, bool download, CancellationToken cancellation)
    {
        var row = await db.CompanyRegistrationRequests.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.CommercialRegisterFile, x.CommercialRegisterName }).SingleOrDefaultAsync(cancellation);
        var path = documents.Locate(row?.CommercialRegisterFile);
        if (path == null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, "application/pdf",
            download ? row!.CommercialRegisterName ?? "commercial-register.pdf" : null, enableRangeProcessing: true);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, CancellationToken cancellation)
    {
        var changed = await db.CompanyRegistrationRequests
            .Where(x => x.Id == id && x.ApprovedAt == null && x.PasswordHash != null)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.PasswordHash, (string?)null), cancellation);
        TempData["Decision"] = changed == 1 ? "تم رفض الطلب." : "تمت مراجعة الطلب مسبقًا.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellation)
    {
        IdentityUser user;
        await using (var transaction = await db.Database.BeginTransactionAsync(cancellation))
        {
            var claimed = await db.CompanyRegistrationRequests.Where(row => row.Id == id && row.ApprovedAt == null && row.PasswordHash != null)
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.ApprovedAt, DateTime.UtcNow), cancellation);
            if (claimed == 0)
            {
                TempData["Decision"] = "تمت مراجعة الطلب مسبقًا.";
                return RedirectToAction(nameof(Index));
            }
            var request = await db.CompanyRegistrationRequests.SingleAsync(row => row.Id == id, cancellation);
            if (request.PasswordHash == null || await users.FindByNameAsync(request.Email) != null)
                return Undecided(id, "البريد مستخدم بحساب موجود.");
            if (!await roles.RoleExistsAsync("Company"))
            {
                var role = await roles.CreateAsync(new IdentityRole("Company"));
                if (!role.Succeeded && !await roles.RoleExistsAsync("Company")) return StatusCode(503);
            }
            user = new IdentityUser { Email = request.Email, UserName = request.Email, PasswordHash = request.PasswordHash };
            var created = await users.CreateAsync(user);
            if (!created.Succeeded) return Undecided(id, "تعذّر إنشاء الحساب. راجع البريد الإلكتروني.");
            if (!(await users.AddToRoleAsync(user, "Company")).Succeeded) return StatusCode(503);
            db.Companies.Add(new Company { Name = request.CompanyName, Email = request.Email, OwnerUserId = user.Id,
                Industry = request.Industry,
                Address = request.Address,
                Phone = request.Phone,
                WebsiteUrl = request.WebsiteUrl,
                ContactPerson = request.ContactPerson,
                Description = request.Description });
            request.PasswordHash = null;
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
        }
        var sent = await confirmation.Send(user, code => Url.Page("/Account/ConfirmEmail", null, new
        {
            area = "Identity", userId = user.Id, code,
            returnUrl = Url.Content("~/saei/company/dashboard.html")
        }, Request.Scheme));
        TempData["Decision"] = sent
            ? "تمت الموافقة على الشركة."
            : "تمت الموافقة على الشركة، لكن تعذّر إرسال رسالة التأكيد. يمكن للشركة طلب رابط جديد من صفحة تسجيل الدخول.";
        return RedirectToAction(nameof(Index));
    }

    // The open transaction rolls back when the caller returns, so the request stays pending.
    private RedirectToActionResult Undecided(int id, string message)
    {
        TempData["DecisionError"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }
}

public sealed record CompanyRequestRow(int Id, string Name, string Email, DateTime RequestedAt, DateTime? ApprovedAt, bool Rejected, bool HasDocument);
public sealed record CompanyRequestDetails(int Id, string Name, string Email, string? Industry, string? Address, string? Phone,
    string? WebsiteUrl, string? ContactPerson, string? Description, DateTime RequestedAt, DateTime? ApprovedAt, bool Rejected,
    string? DocumentFile, string? DocumentName, long? DocumentSize);
