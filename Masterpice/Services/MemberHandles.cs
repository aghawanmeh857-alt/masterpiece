using System.Text.RegularExpressions;
using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public static class MemberHandles
{
    public const string ClaimType = "saei:handle";
    public const string ReservedPrefix = "saei_";
    public const string InvalidMessage = "استخدم 3 إلى 24 حرفًا إنجليزيًا أو رقمًا، ويمكنك إضافة نقطة أو شرطة سفلية. الأسماء التي تبدأ بـ saei_ محجوزة.";
    public const string TakenMessage = "اسم المستخدم مستخدم. اختار اسمًا ثانيًا.";

    public static string Normalize(string? value) => (value ?? "").Trim().TrimStart('@').ToLowerInvariant();

    public static bool IsValid(string value) =>
        !value.StartsWith(ReservedPrefix, StringComparison.Ordinal) &&
        Regex.IsMatch(value, @"\A[a-z0-9][a-z0-9_.]{2,23}\z");

    public static Task<bool> IsTaken(ApplicationDbContext db, string username, string? exceptUserId,
        CancellationToken cancellation) => db.UserClaims.AnyAsync(
            row => row.ClaimType == ClaimType && row.ClaimValue == username && row.UserId != exceptUserId,
            cancellation);

    // Both registration and profile edits hold this lock until their transaction commits.
    public static async Task<bool> TryLock(ApplicationDbContext db, CancellationToken cancellation)
    {
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {"SaeiMemberHandles"},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
            SELECT @result AS Value;
            """).ToListAsync(cancellation);
        return result[0] >= 0;
    }
}
