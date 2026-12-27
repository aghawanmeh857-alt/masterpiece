using System.Text.Json;

namespace Masterpice;

public sealed class PublishedCovers(IWebHostEnvironment environment, IConfiguration configuration)
{
    public const long SizeLimit = 10 * 1024 * 1024;
    public const long RequestLimit = 2 * SizeLimit + 262_144;
    private const string InvalidCover = "اختر صورة JPG أو PNG أو WebP صحيحة بحجم لا يتجاوز 10 ميغابايت.";
    private const string InvalidPdf = "اختر ملف PDF صحيحًا بحجم لا يتجاوز 10 ميغابايت.";
    private static readonly JsonSerializerOptions RequestJson = new(JsonSerializerDefaults.Web);
    private readonly string directory = Path.GetFullPath(configuration["PublishingCovers:Directory"] ??
        Path.Combine(environment.ContentRootPath, "App_Data", "published-covers"));

    private readonly string memberDirectory = Path.GetFullPath(configuration["MemberDocuments:Directory"] ??
        Path.Combine(environment.ContentRootPath, "App_Data", "member-documents"));

    public static async Task<PublishInput<T>> ReadInput<T>(HttpRequest request, CancellationToken cancellation)
        where T : class
    {
        try
        {
            if (request.HasFormContentType)
            {
                var form = await request.ReadFormAsync(cancellation);
                var json = form["payload"].ToString();
                if (json.Length is 0 or > 40_000) return new(null, null, false, null, false);
                return new(JsonSerializer.Deserialize<T>(json, RequestJson), form.Files.GetFile("coverImage"),
                    form["removeCover"] == "true", form.Files.GetFile("publicationPdf"), form["removePdf"] == "true");
            }
            if (request.HasJsonContentType())
                return new(await request.ReadFromJsonAsync<T>(cancellation), null, false, null, false);
        }
        catch (JsonException) { }
        catch (InvalidDataException) { }
        return new(null, null, false, null, false);
    }

    public Task<CoverWrite?> Write(IFormFile? file, PathString pathBase, CancellationToken cancellation) =>
        WriteFile(file, pathBase + "/media/covers", directory, pdf: false, cancellation);

    public async Task<CoverWrite> WriteMemberFile(IFormFile file, PathString pathBase, bool pdf, CancellationToken cancellation) =>
        (await WriteFile(file, pathBase + "/member-profile/files", memberDirectory, pdf, cancellation))!;

    public (string Path, string Type)? LocateMemberFile(string name) =>
        LocateFile(name, memberDirectory, Path.GetExtension(name) == ".pdf");

    public async Task<PublicationWrite> WritePublication<T>(PublishInput<T> input, PathString pathBase,
        CancellationToken cancellation) where T : class
    {
        var cover = await Write(input.CoverImage, pathBase, cancellation);
        try
        {
            return new PublicationWrite(cover, await WriteFile(input.Pdf, pathBase + "/media/documents", directory, pdf: true, cancellation));
        }
        catch
        {
            cover?.Dispose();
            throw;
        }
    }

    private async Task<CoverWrite?> WriteFile(IFormFile? file, string route, string destinationDirectory, bool pdf,
        CancellationToken cancellation)
    {
        if (file == null) return null;
        var headerLength = pdf ? 5 : 12;
        var error = pdf ? InvalidPdf : InvalidCover;
        if (file.Length < headerLength || file.Length > SizeLimit) throw new InvalidDataException(error);

        await using var source = file.OpenReadStream();
        var header = new byte[headerLength];
        await source.ReadExactlyAsync(header, cancellation);
        var extension = pdf ? (header.AsSpan().SequenceEqual("%PDF-"u8) ? ".pdf" : null) : Format(header);
        if (extension == null) throw new InvalidDataException(error);

        Directory.CreateDirectory(destinationDirectory);
        var filename = Guid.NewGuid().ToString("N") + extension;
        var destination = Path.Combine(destinationDirectory, filename);
        var image = new CoverWrite(destination, $"{route}/{filename}");
        try
        {
            await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                64 * 1024, FileOptions.Asynchronous);
            await output.WriteAsync(header, cancellation);
            await source.CopyToAsync(output, cancellation);
            return image;
        }
        catch
        {
            image.Dispose();
            throw;
        }
    }

    public (string Path, string Type)? Locate(string name, bool pdf = false) => LocateFile(name, directory, pdf);

    private static (string Path, string Type)? LocateFile(string name, string sourceDirectory, bool pdf)
    {
        var suffix = Path.GetExtension(name);
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out var id) ||
            !string.Equals(name, id.ToString("N") + suffix, StringComparison.Ordinal)) return null;
        var type = suffix switch
        {
            ".jpg" when !pdf => "image/jpeg",
            ".png" when !pdf => "image/png",
            ".webp" when !pdf => "image/webp",
            ".pdf" when pdf => "application/pdf",
            _ => null
        };
        if (type == null) return null;
        var path = Path.Combine(sourceDirectory, name);
        return File.Exists(path) ? (path, type) : null;
    }

    private static string? Format(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ".png";
        if (header.StartsWith(new byte[] { 255, 216, 255 })) return ".jpg";
        if (header[..4].SequenceEqual("RIFF"u8) && header[8..].SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }

    public sealed record PublishInput<T>(T? Value, IFormFile? CoverImage, bool RemoveCover, IFormFile? Pdf, bool RemovePdf) where T : class;

    public sealed class PublicationWrite(CoverWrite? cover, CoverWrite? pdf) : IDisposable
    {
        public string? CoverUrl => cover?.Url;
        public string? PdfUrl => pdf?.Url;

        public void Commit()
        {
            cover?.Commit();
            pdf?.Commit();
        }

        public void Dispose()
        {
            cover?.Dispose();
            pdf?.Dispose();
        }
    }

    public sealed class CoverWrite(string file, string url) : IDisposable
    {
        private bool committed;
        public string Url { get; } = url;
        public void Commit() => committed = true;
        public void Dispose()
        {
            if (!committed) File.Delete(file);
        }
    }
}
