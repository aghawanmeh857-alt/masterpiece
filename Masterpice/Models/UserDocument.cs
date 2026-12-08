using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{//documentation for user documents as CV
    public class UserDocument
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; }
        public string? DocumentType { get; set; }
        public string? FileName { get; set; }
        public string? FileUrl { get; set; }
        public string? FileType { get; set; }
        public int? FileSizeBytes { get; set; }
        public DateTime? UploadedAt { get; set; }
    }
}
