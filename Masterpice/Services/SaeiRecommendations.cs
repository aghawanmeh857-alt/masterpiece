using System.Text.RegularExpressions;
using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

// Murshid's suggestions. They come from published content and the member's own profile, without the language model.
public sealed class SaeiRecommendations(ApplicationDbContext db)
{
    public sealed record Pick(string Kind, int Id, string Title, string? Cover, string? By, decimal? Price,
        DateTime? Date, string[] Skills, bool SameField, string Path);
    public sealed record Result(string Answer, Pick[] Picks, string? English = null, MurshidAccount.Line[]? Lines = null);

    private sealed record Item(string Kind, int Id, string Title, string? Category, string? Skills, string? Text,
        string? Cover, string? By, decimal? Price, DateTime? Date, DateTime? Created, int? Seats = null);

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
        @"[أا]فضل|[أا]حسن|[أا]نسب|ناسبني|مناسب|رشح|[أا]نصح|[أا]قترح|[أا]عطيني|جيبلي|جبلي|(?<!\p{L})هات(?!\p{L})|ورجيني|[أا]عرض|recommend|suggest|suit|best|show me|find me", Plain);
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

    // The word that carries the subject of one question into the next.
    public static string KindWord(string previous) => NamedKinds(previous).FirstOrDefault() switch
    {
        "course" => " (دورة)", "job" => " (وظيفة)", "internship" => " (تدريب)", "project" => " (مشروع)", "event" => " (فعالية)", _ => ""
    };

    public static string[] NamedKinds(string question)
        => Kinds.Where(kind => kind.Words.IsMatch(question)).Select(kind => kind.Kind).ToArray();

    // Questions about what is on the site now: what is open, on which subject, for how much, when, and how many seats are left.
    private static readonly Regex LooksUp = new(
        @"(?:^|\s)(?:شو في|شو فيه|في|فيه|هل|يوجد|عندكم|متوفر\S*|متاح\S*|كم|سعر\S*|بكم|قديش|اديش|متي|امتي|اقرب|الجاي\S*|القادم\S*|بدي|ابي|اريد|بدور|دورلي|ابحث|شو (?:ال)?(?:دورات|وظائف|مشاريع|تدريبات|فعاليات)|اعطيني|ورجيني|available|any|how many|how much|price|cost|when|next|what|looking for|i want)(?:\s|$)", Plain);
    private static readonly Regex NotALookup = new(
        @"كيف|وين|ليش|يعني|الفرق|لازم|اشرح|احكيلي|عندي|انشر|انشئ|اضيف|اكتب|احذف|الغي|اسحب|شركة|شركه|شهاد|طلب|خطه|راتب|\bhow (?:do|can|to)\b|where|why|\bmy\b|write|delete|publish|difference|salary", Plain);
    private static readonly Regex Single = new(@"^\W*(?:ال)?(?:دورات?|دورة|كورسات?|وظائف|وظيفة|مشاريع|مشروع|تدريبات?|فعاليات|فعالية|ورشات|ورشة|courses?|jobs?|projects?|events?|internships?)\W*$", Plain);
    // "وظائف هجينة", "دورات تصميم": a section and its subject, with nothing else.
    private static readonly Regex Short = new(@"^\W*(?:دورات?|دورة|كورسات?|وظائف|وظيفة|مشاريع|تدريبات?|تدريب|فعاليات|ورشات)\s+\S+(?:\s+\S+)?\W*$", Plain);
    private static readonly HashSet<string> Filler = new(StringComparer.OrdinalIgnoreCase)
    {
        "شو","في","فيه","هل","يوجد","عندكم","كم","بكم","قديش","اديش","متي","امتي","بدي","ابي","اريد","بدور","ابحث","دورلي","اقرب","سعر","سعرها","سعره","ثمن","رسوم",
        "مقعد","مقاعد","مقاعدها","ضايل","باقي","باقيه","ضل","ظل","عدد","هلا","هلق","حاليا","اليوم","موعد","تاريخ","الموقع","سعي","عن","علي","من","مع","او","و","هي","هو","ها","لو","سمحت",
        "مجال","مجالي","اشي","شي","ممكن","لي","الي","اقدم","اقدّم","اسجل","احجز","اتعلم","اشتغل","جديد","جديده","اللي","يلي","مدتها","مدته","قصيره","قصير","طويله","ادرس","كيف","بقدر","نفسي","حاب","حابب","بسرعه","بسهوله","learn","like","available","any","there","are","is","do","you","have","what","which","how","many","much","the","for","in","on","at","of","does","cost","price",
        "when","next","seats","left","i","want","looking","a","an","to","about","me","show","open","now","site"
    };
    private static readonly (Regex Word, string Same)[] Synonyms =
    [
        (new("^(?:بايثون|بايثن|بيثون)$", Plain), "python"), (new("^(?:جافاسكربت|جافا سكربت|جافاسكريبت)$", Plain), "javascript"), (new("^جافا$", Plain), "java"),
        (new("^(?:رياكت|ريأكت)$", Plain), "react"), (new("^(?:فيجما|فقما|فيغما)$", Plain), "figma"), (new("^(?:اكسل|إكسل)$", Plain), "excel"),
        (new("^(?:فوتوشوب)$", Plain), "photoshop"), (new("^(?:php|بي اتش بي)$", Plain), "php"), (new("^(?:ويب)$", Plain), "web")
    ];

    // A price or a number of seats of one thing.
    public static bool AsksForFigures(string normalized) => Regex.IsMatch(normalized, @"(?:^|\s)(?:كم|سعر\S*|بكم|قديش|اديش|price|cost|how much|how many)(?:\s|$)|مقعد|مقاعد|seats?", Plain);

    public static string[]? LookupKinds(string normalized)
    {
        var kinds = NamedKinds(normalized);
        // "I want to learn design" is a request for courses.
        if (kinds.Length == 0 && Regex.IsMatch(normalized, @"(?:بدي|حابب?ه?|كيف|ممكن|بقدر|نفسي)\s+(?:بقدر\s+)?(?:اتعلم|ادرس)\s+\p{L}|(?:want|like) to learn", Plain)) return ["course"];
        return kinds.Length > 0 && !NotALookup.IsMatch(normalized) && (LooksUp.IsMatch(normalized) || Single.IsMatch(normalized) || Short.IsMatch(normalized)) ? kinds : null;
    }

    public async Task<Result> LookupAsync(string normalized, string[] kinds, CancellationToken stop)
    {
        var items = (await Available("", kinds, stop, true)).ToArray();
        var subjects = Regex.Matches(normalized, @"[\p{L}\p{N}#+.]{2,}").Select(match => match.Value.Trim('.'))
            .Where(word => !Filler.Contains(word) && !Asks.IsMatch(word) && !Regex.IsMatch(word, @"^متاح|^متوفر|^الجاي|^جاي|^القادم|^قادم|^قريب|^مجاني|^free$|^اقرب|^ضايل|^مدفوع", Plain) &&
                !Kinds.Any(kind => kind.Words.IsMatch(word))).Select(word => Regex.Replace(word, @"^(?:بال|لل|وال|ال)(?=\p{L}{2})", "")).ToArray();
        // "بتصميم" may be a word with a preposition, or a word such as "بايثون" that starts with the same letter.
        bool About(Item item, string word) => Names(item, word) || word.Length > 3 && (word[0] is 'ب' or 'ل' or 'و') && Names(item, word[1..]);
        bool Names(Item item, string word)
        {
            var text = MurshidAccount.Normalize($"{item.Title} {item.Skills} {item.Category} {item.Text}");
            return Regex.IsMatch(text, @"(?<![\p{L}\p{N}])(?:و|ب|ل)?(?:ال|ل)?" + Regex.Escape(word) + @"(?![\p{L}\p{N}#+])", Plain) ||
                Synonyms.Any(pair => pair.Word.IsMatch(word) && Has(text, pair.Same)) ||
                Fields.Any(field => field.Words.IsMatch(word) && string.Equals(item.Category, field.Name, StringComparison.OrdinalIgnoreCase));
        }
        // A word of the title says more than a word of the description.
        double Points(Item item) => subjects.Sum(word => About(item, word) ? Has(MurshidAccount.Normalize(item.Title), word) ? 3.0 : 1.0 : 0);
        var free = Regex.IsMatch(normalized, @"مجاني|ببلاش|\bfree\b", Plain);
        var soon = Regex.IsMatch(normalized, @"متي|امتي|اقرب|قريب|الجاي|القادم|when|next", Plain);
        var pool = items.Where(item => !free || item.Kind is "job" or "project" || item.Price is null or 0).ToArray();
        var scored = pool.Select(item => (Item: item, Score: Points(item))).ToArray();
        var top = scored.Length == 0 ? 0 : scored.Max(row => row.Score);
        var found = (subjects.Length == 0 ? pool : scored.Where(row => row.Score > 0 && (subjects.Length == 1 && !AsksForFigures(normalized) || row.Score >= top - 1)).OrderByDescending(row => row.Score).Select(row => row.Item)).ToArray();
        if (soon) found = found.OrderBy(item => item.Date == null).ThenBy(item => item.Date).ToArray();
        var (one, two, few, many, plural, english) = kinds.Length > 1 ? ("خيار واحد", "خيارين", "خيارات", "خيار", "خيارات", "option") : kinds[0] switch
        {
            "course" => ("دورة وحدة", "دورتين", "دورات", "دورة", "دورات", "course"),
            "job" => ("وظيفة وحدة", "وظيفتين", "وظائف", "وظيفة", "وظائف", "job"),
            "internship" => ("فرصة تدريب وحدة", "فرصتين تدريب", "فرص تدريب", "فرصة تدريب", "فرص تدريب", "training opportunity"),
            "project" => ("مشروع واحد", "مشروعين", "مشاريع", "مشروع", "مشاريع", "project"),
            _ => ("فعالية وحدة", "فعاليتين", "فعاليات", "فعالية", "فعاليات", "event")
        };
        string Many(int n) => MurshidAccount.Count(n, one, two, few, many);
        string Eng(int n) => n == 1 ? "1 " + english : n + " " + (english.EndsWith('y') ? english[..^1] + "ies" : english + "s");
        if (Regex.IsMatch(normalized, @"مقعد|مقاعد|seats?", Plain) && found.Any(item => item.Seats != null))
        {
            var rows = found.Take(6).Select(item => new MurshidAccount.Line(item.Title, item.Seats is not { } left ? "بدون حد"
                : left <= 0 ? "اكتملت المقاعد" : "باقي " + MurshidAccount.Count(left, "مقعد واحد", "مقعدين", "مقاعد", "مقعد"))).ToArray();
            if (found.Length > 1) return new("هاي المقاعد الباقية:", Picks(found.Take(3)), "Here are the seats left:", rows);
        }
        var freeWord = free ? " مجانية" : "";
        var freeEnglish = free ? " free" : "";
        if (items.Length == 0) return new($"ما في {plural} متاحة حاليًا. جرّب قسم ثاني أو ارجع بعدين.", [], $"There are no open {english}s right now.");
        if (found.Length == 0)
        {
            var rest = Picks(items.Take(3));
            var subject = string.Join(" ", subjects);
            return new(subject.Length > 0 ? $"ما لقيت {plural}{freeWord} عن «{subject}» حاليًا. هاي {plural} ثانية متاحة:" : $"ما في {plural}{freeWord} حاليًا. هاي المتاح:",
                rest, $"I found no{freeEnglish} {english}s on that subject. Here is what is open:");
        }
        if (soon && found[0].Date is { } when) return new($"أقرب {(kinds.Length == 1 && kinds[0] == "event" ? "فعالية" : "موعد")}: «{found[0].Title}» يوم {when:dd/MM/yyyy}.",
            Picks(found.Take(3)), $"The nearest is “{found[0].Title}” on {when:dd/MM/yyyy}.");
        // One clear match gets its facts in the sentence itself.
        if (found.Length == 1 && subjects.Length > 0)
        {
            var item = found[0];
            var price = item.Kind switch
            {
                "job" => item.Price > 0 ? $"راتبها {item.Price:0.##} دولار بالشهر" : "الراتب مش محدد",
                "project" => item.Price > 0 ? $"ميزانيته {item.Price:0.##} دولار" : "الميزانية مش محددة",
                _ => item.Price > 0 ? $"السعر {item.Price:0.##} دولار" : "مجاني"
            };
            var priceEnglish = item.Price > 0 ? $"{item.Price:0.##} USD" : item.Kind is "job" or "project" ? "amount not set" : "free";
            var seats = item.Seats is not { } left ? "" : left <= 0 ? "، والمقاعد اكتملت" : $"، وباقي {MurshidAccount.Count(left, "مقعد واحد", "مقعدين", "مقاعد", "مقعد")}";
            var seatsEnglish = item.Seats is not { } open ? "" : open <= 0 ? ", fully booked" : $", {open} seat{(open == 1 ? "" : "s")} left";
            return new($"«{item.Title}»: {price}{seats}.", Picks(found), $"“{item.Title}”: {priceEnglish}{seatsEnglish}.");
        }
        var about = subjects.Length > 0 ? " عن اللي طلبته" : " متاحة هلأ";
        return new($"في {Many(found.Length)}{freeWord}{about}." + (found.Length > 6 ? " هاي أحدثها:" : ""), Picks(found.Take(6)),
            $"There {(found.Length == 1 ? "is" : "are")} {Eng(found.Length)}{(free ? " that cost nothing" : "")}{(subjects.Length > 0 ? " on that subject" : " open now")}.");
    }

    // A full event or course is mentioned in the answer, but gets no card with a button to join.
    private static Pick[] Picks(IEnumerable<Item> items) => items.Where(item => item.Seats is null or > 0).Select(item => new Pick(item.Kind, item.Id, item.Title, item.Cover, item.By,
        item.Price, item.Date, [], false, PathFor(item))).ToArray();

    // Whether a question really asks for advice on what to choose.
    public static bool AsksForAdvice(string question) => Asks.IsMatch(question);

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
    private async Task<List<Item>> Available(string userId, string[] kinds, CancellationToken stop, bool includeFull = false)
    {
        var today = OpportunityClock.Today;
        var items = new List<Item>();
        if (kinds.Contains("course"))
            items.AddRange(await db.Courses.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && !row.Enrollments.Any(entry => entry.UserId == userId) &&
                    (includeFull || !row.Capacity.HasValue || row.Enrollments.Count < row.Capacity.Value))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("course", row.Id, row.Title!, row.Category, row.Skills, row.Description, row.ImageUrl,
                    row.InstructorName, row.Price, null, row.CreatedAt, row.Capacity == null ? null : row.Capacity - row.Enrollments.Count)).ToListAsync(stop));
        if (kinds.Contains("job"))
            items.AddRange(await db.Jobs.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && (row.Deadline == null || row.Deadline >= today) &&
                    !db.JobApplications.Any(entry => entry.JobId == row.Id && entry.UserId == userId))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("job", row.Id, row.Title!, row.Category, row.Skills, row.Requirements + " " + row.Description + " " + (row.WorkMode == "remote" ? "remote عن بعد" : row.WorkMode == "hybrid" ? "hybrid هجين هجينه" : row.WorkMode == "onsite" ? "onsite حضوري حضوريه" : ""),
                    row.ImageUrl, row.Company.Name, row.Salary, row.Deadline, row.CreatedAt)).ToListAsync(stop));
        if (kinds.Contains("internship"))
            items.AddRange(await db.Internships.AsNoTracking()
                .Where(row => row.Status == "Published" && row.Title != null && (row.Deadline == null || row.Deadline >= today) &&
                    !db.InternshipApplications.Any(entry => entry.InternshipId == row.Id && entry.UserId == userId))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("internship", row.Id, row.Title!, row.Category, row.Skills, row.Requirements + " " + row.Description + " " + (row.WorkMode == "remote" ? "remote عن بعد" : row.WorkMode == "hybrid" ? "hybrid هجين هجينه" : row.WorkMode == "onsite" ? "onsite حضوري حضوريه" : ""),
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
                    (includeFull || !row.Capacity.HasValue || row.Registrations.Count < row.Capacity.Value) &&
                    !db.EventRegistrations.Any(entry => entry.EventId == row.Id && entry.UserId == userId))
                .OrderByDescending(row => row.CreatedAt).Take(200)
                .Select(row => new Item("event", row.Id, row.Title!, row.Category, null, row.Description, row.ImageUrl,
                    row.Location, row.Price, row.StartsAt, row.CreatedAt, row.Capacity == null ? null : row.Capacity - row.Registrations.Count)).ToListAsync(stop));
        return items;
    }
}
