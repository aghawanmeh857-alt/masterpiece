using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

internal static class CourseSeats
{
    internal const string Full = "وصلت الدورة إلى الحد الأقصى للمقاعد.";

    // Enrollment and checkout must take the same transaction-scoped lock.
    internal static Task<bool> Lock(ApplicationDbContext db, int id, CancellationToken ct) => Lock(db, $"SaeiCourseSeats:{id}", ct);

    internal static async Task<bool> Lock(ApplicationDbContext db, string key, CancellationToken ct)
    {
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {key}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 5000;
            SELECT @result AS Value;
            """).ToListAsync(ct);
        return result[0] >= 0;
    }

    internal static Task<bool> IsFull(ApplicationDbContext db, int id, string user, CancellationToken ct)
    {
        var enrolled = db.CourseEnrollments.Where(e => e.CourseId == id);
        var reserved = Reserved(db).Where(item => item.CourseId == id);
        var otherSeatHolders = enrolled.Select(e => e.UserId).Union(reserved.Select(i => i.Order.UserId)).Where(u => u != user);
        return db.Courses.AnyAsync(course => course.Id == id && course.Capacity.HasValue &&
            !enrolled.Any(e => e.UserId == user) && otherSeatHolders.Count() >= course.Capacity.Value, ct);
    }

    // Paid orders, and orders whose payment is still open, both hold a seat.
    internal static IQueryable<OrderItem> Reserved(ApplicationDbContext db) =>
        db.OrderItems.Where(item => item.Order.Payments.Any(payment =>
            (payment.PaymentMethod == PayPalSandbox.Method &&
                (payment.Status == PayPalSandbox.Pending || payment.Status == PayPalSandbox.Paid)) ||
            (payment.PaymentMethod == PreviousGateway.Name && payment.Status == PreviousGateway.Confirmed) ||
            (payment.PaymentMethod == "CliQ Sandbox" && payment.Status == "SandboxConfirmed")));
}
