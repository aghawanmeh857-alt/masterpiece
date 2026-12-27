using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models;

// Load only the references used by this page, in batches instead of one query per row.
public sealed class AdminRecordNames
{
    private readonly Dictionary<string, string> users = new();
    private readonly Dictionary<(string Field, int Id), string> titles = new();
    private readonly Dictionary<int, string> buyers = new();
    private readonly Dictionary<int, string> students = new();
    private readonly Dictionary<int, (string First, string Second)> chats = new();

    public string? User(string? id) => string.IsNullOrEmpty(id) ? null : users.GetValueOrDefault(id, "حساب غير متاح");
    public string? Buyer(int id) => User(buyers.GetValueOrDefault(id));
    public string? Student(int id) => User(students.GetValueOrDefault(id));
    public string? Recipient(int id, string sender) =>
        chats.TryGetValue(id, out var pair) ? User(sender == pair.First ? pair.Second : pair.First) : null;
    public string? Title(string field, int? id) =>
        id.HasValue ? titles.GetValueOrDefault((field, id.Value), "غير متاح") : null;

    public static async Task<AdminRecordNames> LoadAsync(ApplicationDbContext db, IReadOnlyList<object> rows, CancellationToken cancel)
    {
        var names = new AdminRecordNames();
        if (rows.Count == 0) return names;
        var type = rows[0].GetType();
        var userIds = new HashSet<string>();
        foreach (var property in type.GetProperties().Where(p => p.Name.EndsWith("UserId") && p.PropertyType == typeof(string)))
            foreach (var row in rows)
                if (property.GetValue(row) is string id) userIds.Add(id);

        int[] Ids(string field)
        {
            var property = type.GetProperty(field);
            return property == null ? [] : rows.Select(r => property.GetValue(r)).OfType<int>().Distinct().ToArray();
        }

        var orders = Ids("OrderId");
        if (orders.Length > 0)
            foreach (var order in await db.Orders.Where(x => orders.Contains(x.Id)).Select(x => new { x.Id, x.UserId }).ToListAsync(cancel))
            {
                names.buyers[order.Id] = order.UserId;
                userIds.Add(order.UserId);
            }

        var courses = Ids("CourseId").ToHashSet();
        var enrollmentCourses = new Dictionary<int, int>();
        var enrollments = Ids("EnrollmentId");
        if (enrollments.Length > 0)
            foreach (var enrollment in await db.CourseEnrollments.Where(x => enrollments.Contains(x.Id))
                .Select(x => new { x.Id, x.CourseId, x.UserId }).ToListAsync(cancel))
            {
                names.students[enrollment.Id] = enrollment.UserId;
                userIds.Add(enrollment.UserId);
                courses.Add(enrollment.CourseId);
                enrollmentCourses[enrollment.Id] = enrollment.CourseId;
            }

        var chatIds = Ids("ChatId");
        if (chatIds.Length > 0)
            foreach (var chat in await db.Chats.Where(x => chatIds.Contains(x.Id))
                .Select(x => new { x.Id, x.FirstUserId, x.SecondUserId }).ToListAsync(cancel))
            {
                names.chats[chat.Id] = (chat.FirstUserId, chat.SecondUserId);
                userIds.Add(chat.FirstUserId);
                userIds.Add(chat.SecondUserId);
            }

        if (userIds.Count > 0)
        {
            var accounts = await db.Users.Where(x => userIds.Contains(x.Id)).Select(x => new
            {
                x.Id, x.UserName, x.Email,
                Display = db.UserClaims.Where(c => c.UserId == x.Id && c.ClaimType == SaeiPageAccess.DisplayNameClaim)
                    .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(),
                Handle = db.UserClaims.Where(c => c.UserId == x.Id && c.ClaimType == MemberHandles.ClaimType)
                    .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault()
            }).ToListAsync(cancel);
            foreach (var account in accounts)
            {
                var label = account.Display?.Trim();
                var handle = account.Handle?.Trim();
                if (!string.IsNullOrWhiteSpace(handle) && !handle.StartsWith(MemberHandles.ReservedPrefix))
                    label = string.IsNullOrEmpty(label) ? $"@{handle}" : $"{label} (@{handle})";
                names.users[account.Id] = string.IsNullOrEmpty(label) ? account.Email ?? account.UserName ?? "مستخدم" : label;
            }
        }

        async Task LoadTitles(string field, IQueryable<Label> query)
        {
            var ids = field == "CourseId" ? courses.ToArray() : Ids(field);
            if (ids.Length == 0) return;
            foreach (var row in await query.Where(x => ids.Contains(x.Id)).ToListAsync(cancel))
                if (!string.IsNullOrWhiteSpace(row.Name)) names.titles[(field, row.Id)] = row.Name;
        }
        await LoadTitles("CourseId", db.Courses.Select(x => new Label { Id = x.Id, Name = x.Title }));
        await LoadTitles("ProjectId", db.Projects.Select(x => new Label { Id = x.Id, Name = x.Title }));
        await LoadTitles("CompanyId", db.Companies.Select(x => new Label { Id = x.Id, Name = x.Name }));
        await LoadTitles("JobId", db.Jobs.Select(x => new Label { Id = x.Id, Name = x.Title }));
        await LoadTitles("InternshipId", db.Internships.Select(x => new Label { Id = x.Id, Name = x.Title }));
        await LoadTitles("EventId", db.Events.Select(x => new Label { Id = x.Id, Name = x.Title }));
        await LoadTitles("LessonId", db.CourseLessons.Select(x => new Label { Id = x.Id, Name = x.Title }));
        await LoadTitles("OrderItemId", db.OrderItems.Select(x => new Label { Id = x.Id, Name = x.Title }));
        await LoadTitles("JobApplicationId", db.JobApplications.Select(x => new Label { Id = x.Id, Name = x.Job.Title }));
        await LoadTitles("ProjectApplicationId", db.ProjectApplications.Select(x => new Label { Id = x.Id, Name = x.Project.Title }));
        await LoadTitles("InternshipApplicationId", db.InternshipApplications.Select(x => new Label { Id = x.Id, Name = x.Internship.Title }));
        await LoadTitles("EventRegistrationId", db.EventRegistrations.Select(x => new Label { Id = x.Id, Name = x.Event.Title }));
        foreach (var (id, courseId) in enrollmentCourses)
            names.titles[("EnrollmentId", id)] = names.Title("CourseId", courseId) ?? "دورة غير متاحة";
        foreach (var (id, pair) in names.chats)
            names.titles[("ChatId", id)] = $"{names.User(pair.First)} / {names.User(pair.Second)}";
        return names;
    }

    private sealed class Label
    {
        public int Id { get; init; }
        public string? Name { get; init; }
    }
}