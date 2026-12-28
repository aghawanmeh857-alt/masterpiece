using System.Text.RegularExpressions;
using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

// Murshid's suggestions. They come from published content and the member's own profile, without the language model.
public sealed class SaeiRecommendations(ApplicationDbContext db)
{
    public sealed record Pick(string Kind, int Id, string Title, string? Cover, string? By, decimal? Price,
        DateTime? Date, string[] Skills, bool SameField, string Path);
    public sealed record Result(string Answer, Pick[] Picks);

    private sealed record Item(string Kind, int Id, string Title, string? Category, string? Skills, string? Text,
        string? Cover, string? By, decimal? Price, DateTime? Date, DateTime? Created);

    private const RegexOptions Plain = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly (string Kind, Regex Words)[] Kinds =
    [
        ("course", new(@"دورة|دورات|كورس|course", Plain)),
        ("job", new(@"وظيف|وظائف|شغل|\bjobs?\b", Plain)),
        ("internship", new(@"تدريب|internship|training", Plain)),
        ("project", new(@"مشروع|مشاريع|project", Plain)),
        ("event", new(@"فعالي|ورشة|ورشات|event|workshop", Plain))
    ];
    private static readonly Regex Asks = new(
        @"[أا]فضل|[أا]حسن|[أا]نسب|ناسبني|مناسب|رشح|[أا]نصح|[أا]قترح|[أا]عطيني|جيبلي|جبلي|هات|ورجيني|[أا]عرض|recommend|suggest|suit|best|show me|find me", Plain);
    // Questions about using the site, or about records the member already has, belong to the guide.
    private static readonly Regex OtherRequest = new(
        @"كيف|وين|طلباتي|دوراتي|وظائفي|تدريباتي|مشاريعي|مشروعي|فعالياتي|شهاد|[أا]نشر|[أا]نشئ|[أا]ضيف|[أا]كتب|[أا]حذف|[أا]لغي|[أا]سحب|خطة|\bhow\b|where|\bmy\b|write|delete", Plain);
    private static readonly (string Name, Regex Words)[] Fields =
    [
        ("development", new(@"develop|برمج|مبرمج|تطوير|مطو[ّ]?ر|\bweb\b|software|html|css|javascript|python|java|php|react|node|sql|\.net|c#", Plain)),
        ("design", new(@"design|تصميم|مصمم|figma|photoshop|illustrator|\bui\b|\bux\b|جرافيك", Plain)),
        ("marketing", new(@"market|تسويق|مسو[ّ]?ق|\bseo\b|social media|إعلان", Plain))
    ];
    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "الي", "اللي", "على", "عن", "في", "من", "مع", "كل", "بدي", "لي", "إلي", "الى", "إلى", "ملفي", "مهاراتي", "حسب",
        "the", "for", "me", "that", "and", "with", "in", "my", "to", "of", "سعي", "تعلم", "learn"
    };

    // The kinds named in a request for suggestions, or null when it is another sort of question.
    public static string[]? KindsIn(string question)
    {
        if (!Asks.IsMatch(question) || OtherRequest.IsMatch(question)) return null;
        var kinds = NamedKinds(question);
        return kinds.Length > 0 ? kinds : null;
    }

    public static string[] NamedKinds(string question)
        => Kinds.Where(kind => kind.Words.IsMatch(question)).Select(kind => kind.Kind).ToArray();

    public async Task<Result> FindAsync(string userId, string question, string[] kinds, CancellationToken stop)
    {
        if (kinds.Length == 0) kinds = Kinds.Select(kind => kind.Kind).ToArray();
        var profile = await db.MemberProfiles.AsNoTracking().Where(row => row.UserId == userId)
            .Select(row => new { row.Skills, row.Profession, row.Experience, row.Bio }).SingleOrDefaultAsync(stop);

        var skills = Regex.Split(profile?.Skills ?? "", @"[,،;\r\n]+").Select(skill => skill.Trim())
            .Where(skill => skill.Length > 1).Distinct(StringComparer.OrdinalIgnoreCase).Take(30).ToArray();
        var about = $"{profile?.Skills} {profile?.Profession} {profile?.Experience} {profile?.Bio}";
        var fields = Fields.Where(field => field.Words.IsMatch(about)).Select(field => field.Name).ToHashSet();
        // Whatever is left of the question names a subject, such as "python" in "best python courses".
        var subjects = Regex.Matches(question, @"[\p{L}\p{N}#+.]{2,}").Select(match => match.Value.Trim('.'))
            .Where(word => !Common.Contains(word) && !Asks.IsMatch(word) && !Kinds.Any(kind => kind.Words.IsMatch(word))).ToArray();

        var ranked = new List<(Item Item, double Score, string[] Skills, bool SameField)>();
        foreach (var item in await Available(userId, kinds, stop))
        {
            var main = $"{item.Title} {item.Skills} {item.Category}";
            var found = skills.Where(skill => Has(main, skill) || Has(item.Text, skill)).ToArray();
            var sameField = Fields.Any(field => fields.Contains(field.Name) && field.Words.IsMatch(main));
            var score = found.Sum(skill => Has(main, skill) ? 4.0 : 2.0) + (sameField ? 2 : 0) +
                subjects.Sum(word => Has(main, word) ? 6.0 : Has(item.Text, word) ? 2.0 : 0);
            ranked.Add((item, score, found, sameField));
        }
        if (ranked.Count == 0) return new("ما في شي متاح حاليًا بهالقسم. جرّب قسم ثاني.", []);

        var matched = ranked.Any(row => row.Score > 0);
        var perKind = kinds.Length == 1 ? 4 : kinds.Length == 2 ? 3 : 2;
        var picks = ranked.Where(row => !matched || row.Score > 0)
            .GroupBy(row => row.Item.Kind)
            .SelectMany(group => group.OrderByDescending(row => row.Score).ThenByDescending(row => row.Item.Created).Take(perKind))
            .OrderByDescending(row => row.Score).Take(6)
            .Select(row => new Pick(row.Item.Kind, row.Item.Id, row.Item.Title, row.Item.Cover, row.Item.By, row.Item.Price,
                row.Item.Date, row.Skills.Take(3).ToArray(), row.SameField, PathFor(row.Item)))
            .ToArray();
        var answer = matched ? "هاي أفضل الخيارات اللي بتناسبك. اختار اللي بعجبك وقدّم مباشرة."
            : skills.Length == 0 && fields.Count == 0 ? "هاي أحدث الخيارات المتاحة. ضيف مهاراتك بملفك الشخصي عشان أرشّحلك الأنسب."
            : "ما لقيت شي مطابق لمهاراتك حاليًا، بس هاي أحدث الخيارات المتاحة.";
        return new(answer, picks);
    }

    private static bool Has(string? text, string word) => !string.IsNullOrEmpty(text) && Regex.IsMatch(text,
        @"(?<![\p{L}\p{N}])(?:ال)?" + Regex.Escape(word) + @"(?![\p{L}\p{N}#+])", Plain);

    private static string PathFor(Item item) => item.Kind switch
    {
        "course" => $"saei/Academy/Course/course.html?id={item.Id}",
        "job" => $"saei/Jobs/Job/job.html?id={item.Id}#jobApplication",
        "internship" => $"saei/Internships/Internship/internship.html?id={item.Id}#internshipApplication",
        "project" => $"saei/Freelance/Project/project.html?id={item.Id}#projectApplication",
        _ => $"saei/Events/Event/event.html?id={item.Id}#previewFormTitle"
    };

    // Published items the member can still join: open, not their own and not already joined.
    private async Task<List<Item>> Available(string userId, string[] kinds, CancellationToken stop)
    {
        var today = OpportunityClock.Today;
        var items = new List<Item>();
        if (kinds.Contains("course"))
            items.AddRange(await db.Courses.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && !row.Enrollments.Any(entry => entry.UserId == userId) &&
                    (!row.Capacity.HasValue || row.Enrollments.Count < row.Capacity.Value))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("course", row.Id, row.Title!, row.Category, row.Skills, row.Description, row.ImageUrl,
                    row.InstructorName, row.Price, null, row.CreatedAt)).ToListAsync(stop));
        if (kinds.Contains("job"))
            items.AddRange(await db.Jobs.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && (row.Deadline == null || row.Deadline >= today) &&
                    !db.JobApplications.Any(entry => entry.JobId == row.Id && entry.UserId == userId))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("job", row.Id, row.Title!, row.Category, row.Skills, row.Requirements + " " + row.Description,
                    row.ImageUrl, row.Company.Name, row.Salary, row.Deadline, row.CreatedAt)).ToListAsync(stop));
        if (kinds.Contains("internship"))
            items.AddRange(await db.Internships.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && (row.Deadline == null || row.Deadline >= today) &&
                    !db.InternshipApplications.Any(entry => entry.InternshipId == row.Id && entry.UserId == userId))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("internship", row.Id, row.Title!, row.Category, row.Skills, row.Requirements + " " + row.Description,
                    row.ImageUrl, row.Company.Name, row.Price ?? 0, row.Deadline, row.CreatedAt)).ToListAsync(stop));
        if (kinds.Contains("project"))
            items.AddRange(await db.Projects.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && row.OwnerUserId != userId &&
                    (row.Deadline == null || row.Deadline >= today) &&
                    !db.ProjectApplications.Any(entry => entry.ProjectId == row.Id && entry.UserId == userId))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("project", row.Id, row.Title!, row.Category, row.Skills, row.Requirements + " " + row.Description,
                    row.ImageUrl, null, row.Budget, row.Deadline, row.CreatedAt)).ToListAsync(stop));
        if (kinds.Contains("event"))
            items.AddRange(await db.Events.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && (row.StartsAt == null || row.StartsAt >= today) &&
                    !db.EventRegistrations.Any(entry => entry.EventId == row.Id && entry.UserId == userId))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("event", row.Id, row.Title!, row.Category, null, row.Description, row.ImageUrl,
                    row.Location, row.Price, row.StartsAt, row.CreatedAt)).ToListAsync(stop));
        return items;
    }
}
