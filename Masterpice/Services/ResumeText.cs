using System.IO.Compression;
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
        @"^(?:experience(?:\s*&\s*education)?|work experience|employment|education|selected project[s]?|projects|summary|الخبرات|خبرات العمل|التعليم|المشاريع|نبذة)(?:\s*[:：])?$",
        RegexOptions.IgnoreCase);
    private static readonly Regex NegativeSkillMention = new(
        @"\b(?:no experience|not (?:used|worked)|did not|limited to|without|exposure is limited|remains a follow-up)\b|خبرة محدودة|لم أستخدم",
        RegexOptions.IgnoreCase);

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
                ".pdf" => ReadPdf(file, cancellation),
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
        var header = Array.FindIndex(lines, line => SkillsHeader.IsMatch(line));
        if (header < 0) return lines.Where(line => !NegativeSkillMention.IsMatch(line)).ToArray();

        var inline = SkillsHeader.Match(lines[header]).Groups[1].Value;
        return lines.Skip(header + 1).TakeWhile(line => !OtherSection.IsMatch(line))
            .Prepend(inline).Where(line => !NegativeSkillMention.IsMatch(line)).ToArray();
    }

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
            line.StartsWith("SAEI |", StringComparison.OrdinalIgnoreCase))
            return "";
        line = Email.Replace(line, "");
        line = Phone.Replace(line, match => match.Value.Count(char.IsDigit) >= 10 ? "" : match.Value);
        if (!string.IsNullOrWhiteSpace(applicantName))
            line = line.Replace(applicantName, "", StringComparison.OrdinalIgnoreCase);
        return Regex.Replace(line, @"\s+", " ").Trim();
    }
}
