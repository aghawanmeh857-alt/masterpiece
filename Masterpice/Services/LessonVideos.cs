namespace Masterpice;

public sealed class LessonVideos(IWebHostEnvironment environment, IConfiguration configuration)
{
    public const long MaxFileSize = 200 * 1024 * 1024;
    public const long MaxRequestSize = MaxFileSize + 262_144;
    private readonly string directory = Path.GetFullPath(configuration["LessonVideos:Directory"] ??
        Path.Combine(environment.ContentRootPath, "App_Data", "lesson-videos"));

    public async Task<PendingVideo?> Save(IFormFile? video, PathString pathBase, CancellationToken cancellation)
    {
        if (video == null) return null;
        if (video.Length < 12 || video.Length > MaxFileSize)
            throw new InvalidDataException("اختر فيديو MP4 أو WebM بحجم لا يتجاوز 200 ميغابايت.");
        var extension = Path.GetExtension(video.FileName).ToLowerInvariant();
        await using var input = video.OpenReadStream();
        var header = new byte[12];
        await input.ReadExactlyAsync(header, cancellation);
        var valid = extension switch
        {
            ".mp4" => header.AsSpan(4, 4).SequenceEqual("ftyp"u8),
            ".webm" => header.AsSpan(0, 4).SequenceEqual(new byte[] { 26, 69, 223, 163 }),
            _ => false
        };
        if (!valid) throw new InvalidDataException("اختر ملف فيديو MP4 أو WebM صالحًا.");

        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + extension;
        var path = Path.Combine(directory, name);
        var upload = new PendingVideo(path, $"{pathBase}/checkout/lesson-video/{name}");
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
            await output.WriteAsync(header, cancellation);
            await input.CopyToAsync(output, cancellation);
            return upload;
        }
        catch
        {
            upload.Dispose();
            throw;
        }
    }

    public (string Path, string ContentType)? Locate(string name)
    {
        var extension = Path.GetExtension(name);
        if (extension is not (".mp4" or ".webm") ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out var id) ||
            name != id.ToString("N") + extension) return null;

        var path = Path.Combine(directory, name);
        if (!System.IO.File.Exists(path)) return null;
        return (path, extension == ".mp4" ? "video/mp4" : "video/webm");
    }

    public sealed class PendingVideo(string path, string url) : IDisposable
    {
        private bool saved;
        public string Url { get; } = url;
        public void Commit() => saved = true;
        public void Dispose()
        {
            if (!saved) System.IO.File.Delete(path);
        }
    }
}
