namespace Masterpice;

/// <summary>Private storage for company registration documents. Only CompanyRequestsController serves them.</summary>
public sealed class CompanyDocuments(IWebHostEnvironment environment, IConfiguration configuration)
{
    public const long MaxFileSize = 10 * 1024 * 1024;
    // Leaves room for a slightly oversized file to receive a readable validation message.
    public const long RequestLimit = 2 * MaxFileSize + 262_144;
    private const string InvalidFile = "اختر ملف PDF صحيحًا بحجم لا يتجاوز 10 ميغابايت.";
    private readonly string directory = Path.GetFullPath(configuration["CompanyDocuments:Directory"] ??
        Path.Combine(environment.ContentRootPath, "App_Data", "company-documents"));

    public async Task<PendingDocument> Write(IFormFile file, CancellationToken cancellation)
    {
        var name = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (file.Length < 32 || file.Length > MaxFileSize ||
            !Path.GetExtension(name).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(InvalidFile);

        await using var source = file.OpenReadStream();
        var header = new byte[5];
        await source.ReadExactlyAsync(header, cancellation);
        var tail = new byte[Math.Min(2048, file.Length)];
        source.Position = file.Length - tail.Length;
        await source.ReadExactlyAsync(tail, cancellation);
        if (!header.AsSpan().SequenceEqual("%PDF-"u8) || tail.AsSpan().IndexOf("%%EOF"u8) < 0)
            throw new InvalidDataException(InvalidFile);
        source.Position = 0;

        Directory.CreateDirectory(directory);
        var stored = Guid.NewGuid().ToString("N") + ".pdf";
        var display = name.Length <= 180 ? name : name[..176] + ".pdf";
        var pending = new PendingDocument(Path.Combine(directory, stored), stored, display, file.Length);
        try
        {
            await using var output = new FileStream(Path.Combine(directory, stored), FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 64 * 1024, FileOptions.Asynchronous);
            await source.CopyToAsync(output, cancellation);
            return pending;
        }
        catch
        {
            pending.Dispose();
            throw;
        }
    }

    public string? Locate(string? name)
    {
        if (name == null || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out var id) ||
            name != id.ToString("N") + ".pdf") return null;
        var path = Path.Combine(directory, name);
        return File.Exists(path) ? path : null;
    }

    public sealed class PendingDocument(string path, string file, string displayName, long size) : IDisposable
    {
        private bool committed;
        public string File { get; } = file;
        public string DisplayName { get; } = displayName;
        public long Size { get; } = size;
        public void Commit() => committed = true;
        public void Dispose()
        {
            if (!committed) System.IO.File.Delete(path);
        }
    }
}
