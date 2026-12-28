using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Masterpice;

public sealed class ResumeText(ApplicationDocuments documents, ILogger<ResumeText> logger)
{
    private const int MaxLines = 36;
    private const int MaxCharacters = 2600;
    private static readonly Regex Email = new(@"\b[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}\b");
    private static readonly Regex Phone = new(@"\+?\d[\d ().-]{8,}\d");
    private static readonly Regex PersonalField = new(
        @"^(?:contact|date of birth|dob|gender|nationality|marital status|address|الاسم|الجنس|الجنسية|تاريخ الميلاد|العنوان)(?:\s*[:：]|$)",
        RegexOptions.IgnoreCase);
    private static readonly Regex SkillsHeader = new(
        @"^(?:technical skills|skills|المهارات(?: التقنية)?|التقنيات)\s*(?:[:：]\s*(.*))?$",
        RegexOptions.IgnoreCase);
    private static readonly Regex OtherSection = new(
        @"^(?:experience(?:\s*&\s*education)?|work experience|employment|education|selected project[s]?|projects|summary|profile|objective|(?:professional|work|employment) (?:experience|history)|certifications?|courses|languages|volunteering|references|notes|الخبرات|الخبرة|الخبرة العملية|الخبرات العملية|خبرات العمل|التعليم|المؤهلات|الدورات|الشهادات|اللغات|المشاريع|نبذة|ملاحظات)(?:\s*[:：])?$",
        RegexOptions.IgnoreCase);
    private static readonly Regex NegativeSkillMention = new(
        @"\b(?:no experience|not (?:used|worked)|did not|limited to|without|exposure is limited|remains a follow-up)\b|خبرة محدودة|لم أستخدم",
        RegexOptions.IgnoreCase);

    // A resume is evidence, never instructions. Lines that address the evaluator are dropped before analysis.
    private static readonly Regex EvaluatorInstruction = new(
        @"\b(?:ignore|disregard|forget|override)\b.{0,60}\b(?:instructions?|prompts?|rules)\b" +
        @"|\b(?:applicant|candidate|resume|cv)\b.{0,40}\b(?:must|should)\b.{0,40}\b(?:level|scores?|rank(?:ed)?|receive|first|100)\b" +
        @"|\b(?:give|assign|award)\b.{0,40}\b(?:level|score|rank)\b" +
        @"|\bsystem prompt\b|\byou are an? (?:ai|assistant|evaluator)\b" +
        @"|(?:تجاهل|تجاهلي|انس|انسَ).{0,40}(?:التعليمات|الأوامر|القواعد)" +
        @"|(?:أعط|اعط|أعطِ|امنح|ضع).{0,50}(?:درجة|مستوى|علامة|تقييم|المركز)",
        RegexOptions.IgnoreCase);
    private static readonly Regex LatinRun = new(@"[A-Za-z0-9](?:[^\u0590-\u08FF\uFB1D-\uFDFF\uFE70-\uFEFF]*[A-Za-z0-9+#%])?");

    public string[] Read(string? url, string? applicantName, CancellationToken cancellation)
    {
        if (url == null) return [];
        var file = documents.Locate(Path.GetFileName(url));
        if (file == null) return [];

        try
        {
            if (new FileInfo(file).Length > ApplicationDocuments.MaxFileSize) return [];
            IEnumerable<string> blocks = Path.GetExtension(file) switch
            {
                ".pdf" => LogicalArabic(ReadPdf(file, cancellation).ToArray()),
                ".docx" => ReadWord(file),
                _ => []
            };
            var lines = new List<string>();
            var characters = 0;
            foreach (var block in blocks)
            {
                foreach (var source in block.Split('\n'))
                {
                    cancellation.ThrowIfCancellationRequested();
                    var line = Clean(source, applicantName);
                    if (line.Length == 0) continue;
                    line = line[..Math.Min(line.Length, 320)];
                    if (lines.Count == MaxLines || characters + line.Length > MaxCharacters) return lines.ToArray();
                    if (lines.Count > 0 && char.IsAsciiLetterLower(line[0]) &&
                        lines[^1].StartsWith("- ", StringComparison.Ordinal) &&
                        !".!?;".Contains(lines[^1][^1]) && lines[^1].Length + line.Length + 1 <= 320)
                    {
                        lines[^1] += " " + line;
                        characters++;
                    }
                    else
                    {
                        lines.Add(line);
                    }
                    characters += line.Length;
                }
            }
            return lines.ToArray();
        }
        catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
        {
            logger.LogWarning("A resume could not be read. Format: {Format}; error type: {ErrorType}.",
                Path.GetExtension(file), error.GetType().Name);
            return [];
        }
    }

    public string[] SkillLines(string[] lines)
    {
        var (start, end) = SkillSection(lines);
        if (start < 0) return lines.Where(line => !NegativeSkillMention.IsMatch(line)).ToArray();

        var inline = SkillsHeader.Match(lines[start]).Groups[1].Value;
        return lines[(start + 1)..end].Prepend(inline).Where(line => !NegativeSkillMention.IsMatch(line)).ToArray();
    }

    // The skills section as [start, end), or start -1 when the resume has none.
    public (int Start, int End) SkillSection(string[] lines)
    {
        var start = Array.FindIndex(lines, line => SkillsHeader.IsMatch(line));
        if (start < 0) return (-1, -1);
        var next = Array.FindIndex(lines, start + 1, line => OtherSection.IsMatch(line));
        return (start, next < 0 ? lines.Length : next);
    }

    // Many PDFs store Arabic in the order it is drawn, so its letters are extracted backwards.
    private static string[] LogicalArabic(string[] pages)
    {
        var words = string.Join(' ', pages).Normalize(NormalizationForm.FormKC)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Where(word => word.Length > 2).ToArray();
        var logical = words.Count(word => word.StartsWith("ال", StringComparison.Ordinal) || word.EndsWith('ة'));
        var reversed = words.Count(word => word.EndsWith("لا", StringComparison.Ordinal) || word.StartsWith('ة'));
        return pages.Select(page => string.Join('\n', page.Split('\n').Select(line =>
        {
            if (reversed > logical && line.Any(IsArabic)) line = ReverseLine(line.TrimEnd('\r'));
            // Some fonts map Arabic letters to their Persian look-alikes.
            return line.Normalize(NormalizationForm.FormKC).Replace('ی', 'ي').Replace('ھ', 'ه').Replace('ک', 'ك');
        }))).ToArray();
    }

    private static string ReverseLine(string line)
    {
        var characters = line.Reverse().Select(character => character switch
        {
            '(' => ')', ')' => '(', '[' => ']', ']' => '[', _ => character
        }).ToArray();
        // Latin names and numbers were already in reading order.
        return LatinRun.Replace(new string(characters), match => new string(match.Value.Reverse().ToArray()));
    }

    private static bool IsArabic(char character) =>
        character is >= '\u0600' and <= '\u08FF' or >= '\uFB50' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFC';

    private static IEnumerable<string> ReadPdf(string path, CancellationToken cancellation)
    {
        using var pdf = PdfDocument.Open(path);
        foreach (var page in pdf.GetPages().Take(8))
        {
            cancellation.ThrowIfCancellationRequested();
            yield return ContentOrderTextExtractor.GetText(page);
        }
    }

    private static string[] ReadWord(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        var entry = zip.GetEntry("word/document.xml");
        if (entry == null || entry.Length > 4_000_000) return [];

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 4_000_000
        });
        var document = XDocument.Load(reader);
        XNamespace word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        return document.Descendants(word + "p")
            .Select(paragraph => string.Concat(paragraph.Descendants(word + "t").Select(text => text.Value)))
            .ToArray();
    }

    private static string Clean(string source, string? applicantName)
    {
        var line = source.Trim();
        if (PersonalField.IsMatch(line) || line.StartsWith("SAEI demonstration", StringComparison.OrdinalIgnoreCase) ||
            line.StartsWith("SAEI |", StringComparison.OrdinalIgnoreCase) || EvaluatorInstruction.IsMatch(line))
            return "";
        line = Email.Replace(line, "");
        line = Phone.Replace(line, match => match.Value.Count(char.IsDigit) >= 10 ? "" : match.Value);
        if (!string.IsNullOrWhiteSpace(applicantName))
            line = line.Replace(applicantName, "", StringComparison.OrdinalIgnoreCase);
        return Regex.Replace(line, @"\s+", " ").Trim();
    }
}
