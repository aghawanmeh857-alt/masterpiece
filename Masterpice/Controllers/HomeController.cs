using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace Masterpice.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Management([FromServices] ApplicationDbContext context,
            CancellationToken cancellation)
        {
            var payments = context.Payments.Where(p =>
                (p.PaymentMethod == PayPalSandbox.Method && p.Status == PayPalSandbox.Paid) ||
                (p.PaymentMethod == PreviousGateway.Name && p.Status == PreviousGateway.Confirmed));
            ViewBag.SandboxTotal = await payments.SumAsync(p => p.Amount, cancellation) ?? 0m;
            ViewBag.PaidCount = await payments.CountAsync(cancellation);
            ViewBag.Enrollments = await context.CourseEnrollments.CountAsync(x => x.Status == "Enrolled" || x.Status == "Completed", cancellation);
            ViewBag.Registrations = await context.EventRegistrations.CountAsync(x => x.Status == "Registered", cancellation);
            ViewBag.TrainingCount = await context.InternshipApplications.CountAsync(cancellation);
            var content = context.Projects.Select(row => new { row.Id, Section = "Projects", row.Title, row.Status, row.CreatedAt })
                .Concat(context.Jobs.Select(row => new { row.Id, Section = "Jobs", row.Title, row.Status, row.CreatedAt }))
                .Concat(context.Internships.Select(row => new { row.Id, Section = "Internships", row.Title, row.Status, row.CreatedAt }))
                .Concat(context.Courses.Select(row => new { row.Id, Section = "Courses", row.Title, row.Status, row.CreatedAt }))
                .Concat(context.Events.Select(row => new { row.Id, Section = "Events", row.Title, row.Status, row.CreatedAt }));

            var counts = await content.GroupBy(row => new { row.Section, row.Status })
                .Select(group => new AdminContentCount(group.Key.Section, group.Key.Status, group.Count()))
                .ToListAsync(cancellation);
            var review = await content.Where(row => row.Status == "Pending")
                .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
                .Take(4).Select(row => new AdminReviewItem(row.Id, row.Section, row.Title))
                .ToListAsync(cancellation);
            var recent = await context.UserActivities.Where(row => row.Title != null)
                .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
                .Take(4).Select(row => new AdminActivity(row.Title, row.CreatedAt))
                .ToListAsync(cancellation);
            ViewBag.PendingCompanies = await context.CompanyRegistrationRequests
                .CountAsync(row => row.ApprovedAt == null && row.PasswordHash != null, cancellation);
            ViewBag.RecentCompanyRequests = await context.CompanyRegistrationRequests.AsNoTracking()
                .Where(row => row.ApprovedAt == null && row.PasswordHash != null)
                .OrderByDescending(row => row.RequestedAt).ThenByDescending(row => row.Id)
                .Select(row => row.CompanyName).Take(4).ToListAsync(cancellation);
            var userCount = await context.Users.CountAsync(cancellation);

            return View(new AdminDashboardViewModel(userCount, counts, recent, review));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
