using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public sealed class CheckoutPricing(ApplicationDbContext context)
{
    public async Task<Order?> Price(string? userId, CheckoutItem[]? items, CancellationToken cancellation)
    {
        if (userId == null || items == null || items.Length is < 1 or > 30) return null;

        var keys = new HashSet<(string Kind, int Id)>();
        foreach (var item in items)
        {
            if (item == null || item.Id <= 0 || item.Kind is not ("courses" or "events" or "internships") ||
                !keys.Add((item.Kind, item.Id))) return null;
        }

        var courseIds = keys.Where(key => key.Kind == "courses").Select(key => key.Id).ToArray();
        var eventIds = keys.Where(key => key.Kind == "events").Select(key => key.Id).ToArray();
        var internshipIds = keys.Where(key => key.Kind == "internships").Select(key => key.Id).ToArray();
        var lines = new List<OrderItem>();

        if (courseIds.Length > 0)
        {
            lines.AddRange(await context.Courses.AsNoTracking()
                .Where(row => courseIds.Contains(row.Id) && row.Status == "Published" && row.Title != null)
                .Select(row => new OrderItem { CourseId = row.Id, Title = row.Title, Price = row.Price ?? 0 })
                .ToListAsync(cancellation));
        }

        if (eventIds.Length > 0)
        {
            lines.AddRange(await context.Events.AsNoTracking()
                .Where(row => eventIds.Contains(row.Id) && row.Status == "Published" && row.Title != null)
                .Select(row => new OrderItem { EventId = row.Id, Title = row.Title, Price = row.Price ?? 0 })
                .ToListAsync(cancellation));
        }

        if (internshipIds.Length > 0)
        {
            lines.AddRange(await context.Internships.AsNoTracking()
                .Where(row => internshipIds.Contains(row.Id) && (row.Deadline == null || row.Deadline >= OpportunityClock.Today) && row.Status == "Published" && row.Title != null)
                .Select(row => new OrderItem { InternshipId = row.Id, Title = row.Title, Price = row.Price ?? 0 })
                .ToListAsync(cancellation));
        }

        if (lines.Count != keys.Count || lines.Any(row => row.Price < 0)) return null;
        var total = lines.Sum(row => row.Price!.Value);
        if (total <= 0 || total >= 10_000_000_000_000_000m) return null;

        return new Order
        {
            UserId = userId,
            TotalAmount = total,
            Status = "Sandbox",
            CreatedAt = DateTime.UtcNow,
            Items = lines
        };
    }
}
