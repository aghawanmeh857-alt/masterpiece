using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{
    public class Project
    {
        public int Id { get; set; }
        public string OwnerUserId { get; set; } = string.Empty;//معرف المستخدم الذي أنشأ المشروع
        public IdentityUser OwnerUser { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? PublisherDetails { get; set; }
        public string? ImageUrl { get; set; }
        public string? DetailsPdfUrl { get; set; }
        public string? Category { get; set; }
        public string? ProjectType { get; set; }
        public string? Skills { get; set; }
        public decimal? Budget { get; set; }
        public int? DurationDays { get; set; }
        public DateTime? Deadline { get; set; }
        public string? Status { get; set; }
        public DateTime? CreatedAt { get; set; }

        public ICollection<ProjectApplication> Applications { get; set; }
        public ICollection<FavoriteItem> Favorites { get; set; }
        public ICollection<Chat> Chats { get; set; }
        public ICollection<UserActivity> Activities { get; set; }
    }
}
