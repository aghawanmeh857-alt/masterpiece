using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models
{
    [Index(nameof(UserId), nameof(CourseId), IsUnique = true)]
    public class CourseEnrollment
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; }
        public int? OrderItemId { get; set; }
        public OrderItem? OrderItem { get; set; }
        public string? Status { get; set; }
        public DateTime? EnrolledAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public ICollection<LessonProgress> ProgressEntries { get; set; }
        public ICollection<UserActivity> Activities { get; set; }
    }
}
