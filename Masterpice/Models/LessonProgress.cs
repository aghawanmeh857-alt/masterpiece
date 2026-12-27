using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models
{
    [Index(nameof(EnrollmentId), nameof(LessonId), IsUnique = true)]
    public class LessonProgress
    {
        public int Id { get; set; }
        public int EnrollmentId { get; set; }
        public CourseEnrollment Enrollment { get; set; }
        public int LessonId { get; set; }
        public CourseLesson Lesson { get; set; }
        public bool? IsCompleted { get; set; }
        public int? PlaybackSeconds { get; set; }
        public string? WatchHistory { get; set; }
        public string? Notes { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
