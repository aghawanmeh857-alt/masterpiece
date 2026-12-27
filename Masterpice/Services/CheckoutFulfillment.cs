using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public sealed class CheckoutFulfillment(ApplicationDbContext db, SaeiNotifications notifications)
{
    public async Task<bool> Confirm(Payment payment, string pending, string paid, CancellationToken cancellation)
{
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var time = DateTime.UtcNow;
        var changed = await db.Payments.Where(row => row.Id == payment.Id && row.Status == pending)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, paid)
                .SetProperty(row => row.PaidAt, time), cancellation);
        if (changed == 0)
            return await db.Payments.AnyAsync(row => row.Id == payment.Id && row.Status == paid, cancellation);

        await db.Orders.Where(row => row.Id == payment.OrderId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, paid), cancellation);
        var items = await db.OrderItems.AsNoTracking().Where(row => row.OrderId == payment.OrderId).ToListAsync(cancellation);
        var user = payment.Order.UserId;
        foreach (var item in items)
        {
            if (item.CourseId is int course && !await db.CourseEnrollments.AnyAsync(
                row => row.UserId == user && row.CourseId == course, cancellation))
                db.CourseEnrollments.Add(new CourseEnrollment
                    { UserId = user, CourseId = course, OrderItemId = item.Id, Status = "Enrolled", EnrolledAt = time });
            if (item.EventId is int eventId && !await db.EventRegistrations.AnyAsync(
                row => row.UserId == user && row.EventId == eventId, cancellation))
                db.EventRegistrations.Add(new EventRegistration
                    { UserId = user, EventId = eventId, OrderItemId = item.Id, Status = "Registered", RegisteredAt = time });
        }
        foreach (var item in items)
        {
            var link = item.CourseId is int cid ? $"saei/Academy/Course/course.html?id={cid}"
                : item.EventId is int eid ? $"saei/Events/Event/event.html?id={eid}"
                : $"saei/Internships/Internship/internship.html?id={item.InternshipId}";
            var message = item.InternshipId.HasValue ? "يمكنك الآن تقديم طلب التدريب" : "تم تسجيلك بنجاح";
            await db.CartItems.Where(x => x.UserId == user &&
                ((item.CourseId != null && x.CourseId == item.CourseId) ||
                 (item.EventId != null && x.EventId == item.EventId) ||
                 (item.InternshipId != null && x.InternshipId == item.InternshipId)))
                .ExecuteDeleteAsync(cancellation);
            db.UserActivities.Add(new UserActivity { UserId = user, ActivityType = "order",
                OrderId = payment.OrderId, Title = "تأكيد الدفع · " + item.Title, CreatedAt = time });
            notifications.Add(user, "تم تأكيد الدفع", $"{message} في «{item.Title}» · طلب رقم {payment.OrderId}", link);
        }
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return true;
    }
}
