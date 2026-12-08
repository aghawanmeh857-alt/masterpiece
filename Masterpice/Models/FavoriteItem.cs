using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{
    public class FavoriteItem
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; }
        public int? CourseId { get; set; }
        public Course? Course { get; set; }
        public int? ProjectId { get; set; }
        public Project? Project { get; set; }
        public int? JobId { get; set; }
        public Job? Job { get; set; }
        public int? InternshipId { get; set; }
        public Internship? Internship { get; set; }
        public int? EventId { get; set; }
        public Event? Event { get; set; }
        public DateTime? AddedAt { get; set; }
    }
}
