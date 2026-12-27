using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

public class SaeiAccessController : Controller
{
    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Session([FromServices] ApplicationDbContext context,
        [FromServices] IAntiforgery antiforgery)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(userId))
        {
            return Json(new { signedIn = false });
        }

        var role = SaeiPageAccess.RoleFor(User);
        string? companyName = null;
        var requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken;
        if (role == SaeiPageAccess.Company)
        {
            companyName = await context.OwnedCompanies(userId).AsNoTracking()
                .Select(company => company.Name)
                .FirstOrDefaultAsync(HttpContext.RequestAborted);
        }

        return Json(new
        {
            signedIn = true,
            avatar = await context.UserClaims.Where(c => c.UserId == userId && c.ClaimType == MemberProfileController.AvatarClaim)
                .OrderByDescending(c => c.Id).Select(c => c.ClaimValue).FirstOrDefaultAsync(HttpContext.RequestAborted),
            role,
            companyName = companyName?.Trim(),
            requestToken,
            companyNameToken = role == SaeiPageAccess.Company ? requestToken : null,
            displayName = User.FindFirstValue(SaeiPageAccess.DisplayNameClaim),
            userId,
            email = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity.Name
        });
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? next)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Start), new { next });
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action(nameof(Start), new { next }) });
    }

    [Authorize]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult LoginComplete(string? next)
    {
        var destination = Url.IsLocalUrl(next) ? next : Url.Action(nameof(Start));
        return View("LoginComplete", destination);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register(string? next)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Start), new { next });
        return RedirectToPage("/Account/Register", new { area = "Identity", returnUrl = Url.Action(nameof(Start), new { next }) });
    }

    [Authorize]
    [HttpGet]
    public IActionResult Start(string? next)
    {
        var role = SaeiPageAccess.RoleFor(User);
        var site = Url.Content("~/saei/");
        if (Url.IsLocalUrl(next) && next!.StartsWith(site, StringComparison.OrdinalIgnoreCase))
        {
            var target = new Uri(new Uri("https://saei.invalid"), next);
            if (!target.AbsolutePath.StartsWith(site, StringComparison.OrdinalIgnoreCase)) next = null;
            var path = new PathString(target.AbsolutePath.Substring(Request.PathBase.Value?.Length ?? 0));
            var query = new QueryCollection(QueryHelpers.ParseQuery(target.Query));
            var requiredRole = SaeiPageAccess.RequiredRole(path, query);
            if (next != null && (requiredRole == role || (requiredRole == null && role == SaeiPageAccess.Member)))
            {
                return LocalRedirect(next);
            }
        }

        if (role == SaeiPageAccess.Admin) return RedirectToAction("Management", "Home");
        if (role == SaeiPageAccess.Company) return LocalRedirect("~/saei/company/dashboard.html");
        return LocalRedirect("~/saei/Account/Dashboard/dashboard.html");
    }

    [Authorize]
    [HttpGet]
    public IActionResult Logout(string? theme)
    {
        var returnUrl = Url.Content("~/saei/index.html");
        if (theme is "light" or "dark")
        {
            returnUrl = QueryHelpers.AddQueryString(returnUrl, "theme", theme);
        }

        return RedirectToPage("/Account/Logout", new { area = "Identity", returnUrl });
    }
}

