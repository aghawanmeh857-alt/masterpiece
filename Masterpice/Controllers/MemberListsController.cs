using System.Data;
using System.Security.Claims;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("member-lists")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MemberListsController(ApplicationDbContext db) : Controller
{
    private string MemberId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public record Change(string List, string Kind, int Id, bool Added);

    [HttpGet]
    public async Task<IActionResult> Read(CancellationToken ct)
    {
        var cart = await db.CartItems.Where(x => x.UserId == MemberId).OrderBy(x => x.Id)
            .Select(x => new { x.CourseId, x.EventId, x.InternshipId,
                Title = x.EventId != null ? x.Event!.Title : x.InternshipId != null ? x.Internship!.Title : x.Course!.Title,
                ImageUrl = x.EventId != null ? x.Event!.ImageUrl : x.InternshipId != null ? x.Internship!.ImageUrl : x.Course!.ImageUrl,
                Available = x.EventId != null ? x.Event!.Status == "Published" : x.InternshipId != null ? x.Internship!.Status == "Published" : x.Course!.Status == "Published",
                Price = x.EventId != null ? x.Event!.Price : x.InternshipId != null ? x.Internship!.Price : x.Course!.Price })
            .ToListAsync(ct);
        var favorites = await db.Favorites.Where(x => x.UserId == MemberId).OrderBy(x => x.Id)
            .Select(x => new { x.CourseId, x.EventId, x.InternshipId, x.ProjectId, x.JobId,
                Title = x.JobId != null ? x.Job!.Title : x.ProjectId != null ? x.Project!.Title :
                    x.EventId != null ? x.Event!.Title : x.InternshipId != null ? x.Internship!.Title : x.Course!.Title })
            .ToListAsync(ct);
        var activity = await db.UserActivities.Where(x => x.UserId == MemberId)
            .OrderByDescending(x => x.Id).Take(100)
            .Select(x => new { x.Id, Type = x.ActivityType, x.Title, Date = x.CreatedAt }).ToListAsync(ct);
        return Json(new { cart, favorites, activity });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Save([FromBody] Change? input, CancellationToken ct)
    {
        if (input == null || input.Id <= 0 || input.List is not ("cart" or "favorite")) return BadRequest();
        var (list, kind, id, added) = input;
        var cart = list == "cart";
        if (cart && kind is not ("courses" or "events" or "internships")) return BadRequest();
        var user = MemberId;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var title = kind switch
        {
            "courses" => await db.Courses.Where(x => x.Id == id && (!added || x.Status == "Published")).Select(x => x.Title).FirstOrDefaultAsync(ct),
            "events" => await db.Events.Where(x => x.Id == id && (!added || x.Status == "Published")).Select(x => x.Title).FirstOrDefaultAsync(ct),
            "internships" => await db.Internships.Where(x => x.Id == id && (!added || x.Status == "Published")).Select(x => x.Title).FirstOrDefaultAsync(ct),
            "jobs" => await db.Jobs.Where(x => x.Id == id && (!added || x.Status == "Published")).Select(x => x.Title).FirstOrDefaultAsync(ct),
            "projects" => await db.Projects.Where(x => x.Id == id && (!added || x.Status == "Published")).Select(x => x.Title).FirstOrDefaultAsync(ct),
            _ => null
        };
        if (title == null) return NotFound();
        var now = DateTime.UtcNow;
        if (cart)
        {
            if (added && kind == "courses" && await db.CourseEnrollments.AnyAsync(x =>
                x.UserId == user && x.CourseId == id && (x.Status == "Enrolled" || x.Status == "Completed"), ct))
                return Conflict();
            var matches = db.CartItems.Where(x => x.UserId == user &&
                (kind == "courses" && x.CourseId == id ||
                 kind == "events" && x.EventId == id ||
                 kind == "internships" && x.InternshipId == id));
            if (added)
            {
                if (await matches.AnyAsync(ct)) return NoContent();
                db.CartItems.Add(new CartItem
                {
                    UserId = user, AddedAt = now,
                    CourseId = kind == "courses" ? id : null,
                    EventId = kind == "events" ? id : null,
                    InternshipId = kind == "internships" ? id : null,
                });
            }
            else if (await matches.ExecuteDeleteAsync(ct) == 0) return NoContent();
        }
        else
        {
            var matches = db.Favorites.Where(x => x.UserId == user &&
                (kind == "courses" && x.CourseId == id ||
                 kind == "events" && x.EventId == id ||
                 kind == "internships" && x.InternshipId == id ||
                 kind == "jobs" && x.JobId == id ||
                 kind == "projects" && x.ProjectId == id));
            if (added)
            {
                if (await matches.AnyAsync(ct)) return NoContent();
                db.Favorites.Add(new FavoriteItem
                {
                    UserId = user, AddedAt = now,
                    CourseId = kind == "courses" ? id : null,
                    EventId = kind == "events" ? id : null,
                    InternshipId = kind == "internships" ? id : null,
                    JobId = kind == "jobs" ? id : null,
                    ProjectId = kind == "projects" ? id : null,
                });
            }
            else if (await matches.ExecuteDeleteAsync(ct) == 0) return NoContent();
        }
        db.UserActivities.Add(new UserActivity
        {
            UserId = user, ActivityType = list, CreatedAt = now,
            Title = (added ? "إضافة إلى " : "إزالة من ") + (cart ? "السلة" : "المفضلة") + " · " + title,
            CourseId = kind == "courses" ? id : null,
            EventId = kind == "events" ? id : null,
            InternshipId = kind == "internships" ? id : null,
            JobId = kind == "jobs" ? id : null,
            ProjectId = kind == "projects" ? id : null,
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}