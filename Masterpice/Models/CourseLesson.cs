namespace Masterpice.Models
{
    public class CourseLesson
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; }
        public string? Title { get; set; }
        public string? Content { get; set; }
        public string? VideoUrl { get; set; }
        public string? AttachmentUrl { get; set; }
        public int? SortOrder { get; set; }
        public int? DurationMinutes { get; set; }

        public ICollection<LessonProgress> ProgressEntries { get; set; }
        public ICollection<UserActivity> Activities { get; set; }
    }
}
