using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

internal static class EventSeats
{
    internal const string Full = "اكتملت مقاعد هذه الفعالية.";

    // Free booking and checkout must take the same transaction-scoped lock.
    internal static Task<bool> Lock(ApplicationDbContext db, int id, CancellationToken ct) =>
        CourseSeats.Lock(db, $"SaeiEventSeats:{id}", ct);

    internal static Task<bool> IsFull(ApplicationDbContext db, int id, string user, CancellationToken ct)
    {
        var booked = db.EventRegistrations.Where(row => row.EventId == id);
        var reserved = CourseSeats.Reserved(db).Where(item => item.EventId == id);
        var otherSeatHolders = booked.Select(row => row.UserId).Union(reserved.Select(item => item.Order.UserId)).Where(holder => holder != user);
        return db.Events.AnyAsync(item => item.Id == id && item.Capacity.HasValue &&
            !booked.Any(row => row.UserId == user) && otherSeatHolders.Count() >= item.Capacity.Value, ct);
    }
}
