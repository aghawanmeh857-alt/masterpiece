using System.Text;
using System.Text.Encodings.Web;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CompanyRequestsController(ApplicationDbContext db, UserManager<IdentityUser> users,
    RoleManager<IdentityRole> roles, IEmailSender<IdentityUser> emailSender) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) => View(await db.CompanyRegistrationRequests
        .AsNoTracking().OrderBy(x => x.ApprovedAt.HasValue).ThenByDescending(x => x.RequestedAt)
        .Select(x => new CompanyRequestRow(x.Id, x.CompanyName, x.Email, x.RequestedAt, x.ApprovedAt, x.ApprovedAt == null && x.PasswordHash == null))
        .ToListAsync(cancellation));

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
            if (claimed == 0) return RedirectToAction(nameof(Index));
            var request = await db.CompanyRegistrationRequests.SingleAsync(row => row.Id == id, cancellation);
            if (request.PasswordHash == null || await users.FindByNameAsync(request.Email) != null)
                return Conflict("البريد مستخدم بحساب موجود.");
            if (!await roles.RoleExistsAsync("Company"))
            {
                var role = await roles.CreateAsync(new IdentityRole("Company"));
                if (!role.Succeeded && !await roles.RoleExistsAsync("Company")) return StatusCode(503);
            }
            user = new IdentityUser { Email = request.Email, UserName = request.Email, PasswordHash = request.PasswordHash };
            var created = await users.CreateAsync(user);
            if (!created.Succeeded) return Conflict("تعذّر إنشاء الحساب. راجع البريد الإلكتروني.");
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
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await users.GenerateEmailConfirmationTokenAsync(user)));
        var link = Url.Page("/Account/ConfirmEmail", null, new
        {
            area = "Identity", userId = user.Id, code,
            returnUrl = Url.Content("~/saei/company/dashboard.html")
        }, Request.Scheme);
        if (link != null)
            await emailSender.SendConfirmationLinkAsync(user, user.Email!, HtmlEncoder.Default.Encode(link));
        TempData["Decision"] = "تمت الموافقة على الشركة.";
        return RedirectToAction(nameof(Index));
    }
}

public sealed record CompanyRequestRow(int Id, string Name, string Email, DateTime RequestedAt, DateTime? ApprovedAt, bool Rejected);
