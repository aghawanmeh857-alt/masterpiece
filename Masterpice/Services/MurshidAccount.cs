using System.Globalization;
using System.Text.RegularExpressions;
using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

// Murshid's answers about the member's own records. They are read live, so they never repeat a general instruction.
public sealed class MurshidAccount(ApplicationDbContext db)
{
    // Lines hold titles and states. They are shown under the answer and are never sent to the voice service.
    public sealed record Line(string Title, string Note);
    public sealed record Result(string Answer, string English, Line[] Lines, string Path);

    private const RegexOptions Plain = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly (string Id, Regex Words)[] Questions =
    [
        ("interviews", new(@"(?:متي|موعد|امتي|ايمتا|عندي|هل في).*مقابل|مقابلاتي|(?:when|have).*\binterview", Plain)),
        ("applications", new(@"(?:شو صار|وين وصل|حاله|وضع|كم|شو وضع).*(?:طلب|تقديم)|^\W*طلباتي\W*$|(?:انقبلت|قبلوني|رفضوني|انرفضت|ردوا علي)|وظائف قدمت|(?:status|how many).*\bapplications?\b|\bapplications?\b.*status", Plain)),
        ("courses", new(@"(?:كم|شو|ما هي).*(?:دوراتي|دور[هة] (?:عندي|مسجل)|(?:ال)?دورات (?:الي |اللي |يلي )?(?:عندي|مسجل|سجلت|خلصت))|(?:كم|شو) (?:درس|دورة|دوره) (?:خلصت|انهيت|كملت)|(?:خلصت|انهيت|كملت) (?:كم|شو) (?:درس|دورة|دوره)|^\W*(?:دوراتي|تعلمي)\W*$|(?:كم|شو) (?:نسبه )?(?:تقدمي|انجازي)|my progress", Plain)),
        ("events", new(@"(?:متي|كم|شو).*(?:فعالياتي|حجوزاتي|(?:ال)?فعاليات? (?:الي |اللي |يلي )?(?:عندي|مسجل|حجزت))|^\W*(?:فعالياتي|حجوزاتي)\W*$", Plain)),
        ("notifications", new(@"(?:كم|في|عندي|شو).*(?:اشعار جديد|اشعارات جديده|اشعار عندي)|(?:شو|اخر|احدث|اعرض).*اشعاراتي|شو اشعارات", Plain))
    ];

    // The words are matched against the normalized question. How-to questions belong to the guide.
    public static string? Asked(string normalized) => Regex.IsMatch(normalized, @"^\W*(?:كيف|وين|how|where)\b", Plain)
        ? null : Questions.Where(row => row.Words.IsMatch(normalized)).Select(row => row.Id).FirstOrDefault();

    public Task<Result> AnswerAsync(string id, string user, CancellationToken stop) => id switch
    {
        "interviews" => Interviews(user, stop),
        "courses" => Courses(user, stop),
        "events" => Events(user, stop),
        "notifications" => Notifications(user, stop),
        _ => Applications(user, stop)
    };

    private const string Dashboard = "saei/Account/Dashboard/dashboard.html?tab=";
    private static string Label(string? status) => status switch
    {
        "Accepted" => "مقبول", "Rejected" => "مرفوض", "Hired" => "تم التعيين",
        "Started" => "بدأ التدريب", _ => "قيد المراجعة"
    };

    private async Task<Result> Applications(string user, CancellationToken stop)
    {
        var rows = await db.JobApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { x.Job.Title, x.Status, Date = x.AppliedAt }).ToListAsync(stop);
        rows.AddRange(await db.InternshipApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { x.Internship.Title, x.Status, Date = x.AppliedAt }).ToListAsync(stop));
        rows.AddRange(await db.ProjectApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { x.Project.Title, x.Status, Date = x.AppliedAt }).ToListAsync(stop));
        if (rows.Count == 0) return new("لسا ما قدّمت على أي وظيفة أو تدريب أو مشروع. احكيلي شو مجالك وبعرضلك المتاح.",
            "You have not applied for a job, training or project yet. Tell me your field and I will show what is open.", [], Dashboard + "application");
        var states = rows.GroupBy(row => Label(row.Status)).OrderByDescending(group => group.Count()).ToArray();
        var english = new Dictionary<string, string> { ["مقبول"] = "accepted", ["مرفوض"] = "rejected", 
            ["تم التعيين"] = "hired", ["بدأ التدريب"] = "training started", ["قيد المراجعة"] = "under review" };
        return new($"عندك {Count(rows.Count, "طلب واحد", "طلبين", "طلبات", "طلب")}: {string.Join("، ", states.Select(group => $"{group.Count()} {group.Key}"))}.",
            $"You have {rows.Count} application{(rows.Count == 1 ? "" : "s")}: {string.Join(", ", states.Select(group => $"{group.Count()} {english[group.Key]}"))}.",
            rows.OrderByDescending(row => row.Date).Take(6).Select(row => new Line(row.Title ?? "", Label(row.Status))).ToArray(), Dashboard + "application");
    }

    private async Task<Result> Interviews(string user, CancellationToken stop)
    {
        var now = DateTimeOffset.UtcNow;
        var rows = await db.ProjectApplications.AsNoTracking()
            .Where(x => x.UserId == user && x.Status != "Rejected" && x.InterviewAt != null && x.InterviewAt >= now.AddHours(-1))
            .OrderBy(x => x.InterviewAt).Take(6).Select(x => new { x.Project.Title, x.InterviewAt }).ToListAsync(stop);
        rows.AddRange(await db.JobApplications.AsNoTracking()
            .Where(x => x.UserId == user && x.Status != "Rejected" && x.Status != "Hired" && x.InterviewAt != null && x.InterviewAt >= now.AddHours(-1))
            .OrderBy(x => x.InterviewAt).Take(6).Select(x => new { x.Job.Title, x.InterviewAt }).ToListAsync(stop));
        rows.AddRange(await db.InternshipApplications.AsNoTracking()
            .Where(x => x.UserId == user && x.Status != "Rejected" && x.Status != "Started" && x.InterviewAt != null && x.InterviewAt >= now.AddHours(-1))
            .OrderBy(x => x.InterviewAt).Take(6).Select(x => new { x.Internship.Title, x.InterviewAt }).ToListAsync(stop));
        rows = rows.OrderBy(row => row.InterviewAt).Take(6).ToList();
        if (rows.Count == 0) return new("ما في عندك مقابلات محددة حاليًا. أول ما يتحدد موعد بيوصلك إشعار وبتلاقيه في طلباتي.",
            "You have no interviews scheduled. You will get a notification when one is set.", [], Dashboard + "application");
        var next = Time(rows[0].InterviewAt!.Value);
        return new($"أقرب مقابلة عندك يوم {next}.", $"Your next interview is on {next}.",
            rows.Select(row => new Line(row.Title ?? "", Time(row.InterviewAt!.Value))).ToArray(), Dashboard + "application");
    }

    private async Task<Result> Courses(string user, CancellationToken stop)
    {
        var rows = await db.CourseEnrollments.AsNoTracking().Where(x => x.UserId == user).OrderByDescending(x => x.EnrolledAt)
            .Select(x => new { x.Course.Title, Total = x.Course.Lessons.Count(lesson => lesson.Title != null),
                Done = x.ProgressEntries.Count(entry => entry.IsCompleted == true && entry.Lesson.CourseId == x.CourseId && entry.Lesson.Title != null) })
            .ToListAsync(stop);
        if (rows.Count == 0) return new("لسا ما سجّلت بأي دورة. اسألني عن الدورات المتاحة وبعرضلك ياها.",
            "You have not enrolled in a course yet. Ask me which courses are available.", [], "saei/Academy/academy.html");
        var finished = rows.Count(row => row.Total > 0 && row.Done >= row.Total);
        return new($"مسجّل في {Count(rows.Count, "دورة واحدة", "دورتين", "دورات", "دورة")}، وخلّصت منها {finished}.",
            $"You are enrolled in {rows.Count} course{(rows.Count == 1 ? "" : "s")} and finished {finished}.",
            rows.Take(6).Select(row => new Line(row.Title ?? "", row.Total == 0 ? "0%" : $"{Math.Min(row.Done, row.Total)}/{row.Total} · {Math.Min(100, row.Done * 100 / row.Total)}%")).ToArray(), Dashboard + "course");
    }

    private async Task<Result> Events(string user, CancellationToken stop)
    {
        var today = OpportunityClock.Today;
        var rows = await db.EventRegistrations.AsNoTracking().Where(x => x.UserId == user && (x.Event.StartsAt == null || x.Event.StartsAt >= today))
            .OrderBy(x => x.Event.StartsAt == null).ThenBy(x => x.Event.StartsAt)
            .Select(x => new { x.Event.Title, x.Event.StartsAt }).ToListAsync(stop);
        if (rows.Count == 0) return new("ما في عندك حجوزات لفعاليات قادمة. اسألني عن أقرب فعالية وبعرضلك ياها.",
            "You have no upcoming event bookings. Ask me about the next event.", [], "saei/Events/events.html");
        var first = rows[0].StartsAt is { } start ? start.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : null;
        return new($"عندك {Count(rows.Count, "حجز واحد", "حجزين", "حجوزات", "حجز")} لفعاليات قادمة" + (first == null ? "." : $"، أقربها يوم {first}."),
            $"You have {rows.Count} upcoming booking{(rows.Count == 1 ? "" : "s")}" + (first == null ? "." : $". The next is on {first}."),
            rows.Take(6).Select(row => new Line(row.Title ?? "", row.StartsAt?.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) ?? "")).ToArray(), Dashboard + "event");
    }

    private async Task<Result> Notifications(string user, CancellationToken stop)
    {
        var rows = await db.UserNotifications.AsNoTracking().Where(x => x.UserId == user && x.ReadAt == null)
            .OrderByDescending(x => x.CreatedAt).Select(x => x.Title).ToListAsync(stop);
        return rows.Count == 0
            ? new("ما في إشعارات جديدة عندك.", "You have no new notifications.", [], Dashboard + "application")
            : new($"عندك {Count(rows.Count, "إشعار جديد", "إشعارين جديدين", "إشعارات جديدة", "إشعار جديد")}. اضغط الجرس في الشريط العلوي لتقرأها.",
                $"You have {rows.Count} new notification{(rows.Count == 1 ? "" : "s")}. Open the bell in the top bar.",
                rows.Take(5).Select(title => new Line(title, "")).ToArray(), Dashboard + "application");
    }

    // The interviews a company has coming.
    public static bool AsksInterviews(string normalized) => Regex.IsMatch(normalized, @"(?:متي|موعد|امتي|ايمتا|عندي|هل في|شو|كم|اعرض).*مقابل|^\W*(?:ال)?مقابلات(?:ي)?(?: القادمه| الجايه| اليوم)?\W*$|(?:when|have|any|upcoming).*\binterview", Plain);
    public async Task<Result> CompanyInterviewsAsync(string user, CancellationToken stop)
    {
        var from = DateTimeOffset.UtcNow.AddHours(-1);
        var rows = await db.JobApplications.AsNoTracking()
            .Where(x => x.Job.Company.OwnerUserId == user && x.Status != "Rejected" && x.Status != "Hired" && x.InterviewAt >= from)
            .Select(x => new { x.FullName, x.Job.Title, x.InterviewAt }).ToListAsync(stop);
        rows.AddRange(await db.InternshipApplications.AsNoTracking()
            .Where(x => x.Internship.Company.OwnerUserId == user && x.Status != "Rejected" && x.Status != "Started" && x.InterviewAt >= from)
            .Select(x => new { x.FullName, x.Internship.Title, x.InterviewAt }).ToListAsync(stop));
        const string path = "saei/company/dashboard.html#applicants";
        if (rows.Count == 0) return new("ما في مقابلات قادمة على فرص شركتك. بتحدد الموعد من تفاصيل المتقدّم أو من محادثته.",
            "You have no upcoming interviews. You can set one from the applicant's details or chat.", [], path);
        rows = rows.OrderBy(row => row.InterviewAt).ToList();
        var next = Time(rows[0].InterviewAt!.Value);
        return new($"عندك {Count(rows.Count, "مقابلة واحدة", "مقابلتين", "مقابلات", "مقابلة")} قادمة، أقربها يوم {next}.",
            $"You have {rows.Count} upcoming interview{(rows.Count == 1 ? "" : "s")}. The next is on {next}.",
            rows.Take(6).Select(row => new Line($"{row.FullName} · {row.Title}", Time(row.InterviewAt!.Value))).ToArray(), path);
    }

    // What waits for a company: applications to its own jobs and training that nobody has decided on.
    public static bool AsksApplicants(string normalized) => Regex.IsMatch(normalized, @"(?:كم|شو|في|عندي|هل).*(?:متقدم|طلب|تقديم)|how many.*appl", Plain);
    public async Task<Result> ApplicantsAsync(string user, CancellationToken stop)
    {
        var rows = await db.JobApplications.AsNoTracking().Where(x => x.Job.Company.OwnerUserId == user)
            .Select(x => new { x.Job.Title, x.Status }).ToListAsync(stop);
        rows.AddRange(await db.InternshipApplications.AsNoTracking().Where(x => x.Internship.Company.OwnerUserId == user)
            .Select(x => new { x.Internship.Title, x.Status }).ToListAsync(stop));
        const string path = "saei/company/dashboard.html";
        if (rows.Count == 0) return new("لسا ما في متقدمين على فرص شركتك.", "Nobody has applied to your openings yet.", [], path);
        var waiting = rows.Count(row => Label(row.Status) == "قيد المراجعة");
        return new($"عندك {Count(rows.Count, "طلب تقديم واحد", "طلبين تقديم", "طلبات تقديم", "طلب تقديم")}، منها {waiting} بانتظار مراجعتك.",
            $"You have {rows.Count} application{(rows.Count == 1 ? "" : "s")}, {waiting} waiting for your review.",
            rows.GroupBy(row => row.Title ?? "").OrderByDescending(group => group.Count()).Take(6)
                .Select(group => new Line(group.Key, group.Count().ToString(CultureInfo.InvariantCulture))).ToArray(), path);
    }

    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
    private static string Time(DateTimeOffset value) => TimeZoneInfo.ConvertTime(value, Zone).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    internal static string Count(int n, string one, string two, string few, string many) =>
        n == 1 ? one : n == 2 ? two : n % 100 is >= 3 and <= 10 ? $"{n} {few}" : $"{n} {many}";

    // One spelling for the letters people write in different ways.
    internal static string Normalize(string text)
    {
        text = Regex.Replace(text, @"[\u064B-\u0652\u0640]", "");
        return Regex.Replace(Regex.Replace(Regex.Replace(text, "[أإآ]", "ا"), "ى", "ي"), "ة", "ه")
            .Replace("وظايف", "وظائف").Replace("وظيفه", "وظيفة").Replace("دوره", "دورة").Replace("فعاليه", "فعالية").Replace("ورشه", "ورشة").Trim();
    }
}
