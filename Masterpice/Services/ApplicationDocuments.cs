using System.IO.Compression;

namespace Masterpice;

public sealed class ApplicationDocuments(IWebHostEnvironment environment, IConfiguration configuration)
{
    public const long MaxFileSize = 5 * 1024 * 1024;
    public const long MaxRequestSize = MaxFileSize + 65_536;
    private readonly string directory = Path.GetFullPath(configuration["ApplicationDocuments:Directory"] ??
        Path.Combine(environment.ContentRootPath, "App_Data", "application-documents"));

    public async Task<PublishedCovers.CoverWrite?> Write(IFormFile? file, PathString pathBase, CancellationToken cancellation)
    {
        if (file == null) return null;
        if (file.Length < 8 || file.Length > MaxFileSize) throw InvalidFile();

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var source = file.OpenReadStream();
        var header = new byte[8];
        await source.ReadExactlyAsync(header, cancellation);
        source.Position = 0;
        var valid = extension switch
        {
            ".pdf" => header.AsSpan().StartsWith("%PDF-"u8),
            ".doc" => header.AsSpan().SequenceEqual(new byte[] { 208, 207, 17, 224, 161, 177, 26, 225 }),
            ".docx" => IsWordDocument(source),
            _ => false
        };
        if (!valid) throw InvalidFile();
        source.Position = 0;

        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + extension;
        var path = Path.Combine(directory, name);
        var pending = new PublishedCovers.CoverWrite(path, $"{pathBase}/application-documents/{name}");
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                64 * 1024, FileOptions.Asynchronous);
            await source.CopyToAsync(output, cancellation);
            return pending;
        }
        catch
        {
            pending.Dispose();
            throw;
        }
    }

    public string? Locate(string name)
    {
        var extension = Path.GetExtension(name);
        if (extension is not (".pdf" or ".doc" or ".docx") ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out var id) ||
            name != id.ToString("N") + extension) return null;
        var path = Path.Combine(directory, name);
        return File.Exists(path) ? path : null;
    }

    private static bool IsWordDocument(Stream source)
    {
        using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
        return archive.GetEntry("[Content_Types].xml") != null && archive.GetEntry("word/document.xml") != null;
    }

    private static InvalidDataException InvalidFile() =>
        new("اختر ملف سيرة PDF أو Word صحيحًا بحجم لا يتجاوز 5 ميغابايت.");
}
