using System.Security.Claims;

namespace Masterpice;

internal static class SaeiPageAccess
{
    public const string Admin = "admin";
    public const string Company = "company";
    public const string Member = "member";
    public const string DisplayNameClaim = "saei:display-name";

    public static string RoleFor(ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin")) return Admin;
        if (user.IsInRole("Company")) return Company;
        return Member;
    }

    public static string? RequiredRole(PathString path, IQueryCollection query)
    {
        if (path.Value?.EndsWith(".html", StringComparison.OrdinalIgnoreCase) != true)
        {
            return null;
        }

        if (path.StartsWithSegments("/saei/Admin")) return Admin;
        if (path.StartsWithSegments("/saei/company")) return Company;

        if (path.Equals("/saei/Account/Profile/profile.html", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(query["user"]))
        {
            return null;
        }

        if (path.StartsWithSegments("/saei/Account") ||
            path.StartsWithSegments("/saei/Academy/Cart") ||
            path.StartsWithSegments("/saei/Freelance/Owner") ||
            path.StartsWithSegments("/saei/Meeting"))
        {
            return Member;
        }

        return null;
    }
}
