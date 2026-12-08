using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{
    public class UserActivity
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; }
        public string? ActorUserId { get; set; }
        public IdentityUser? ActorUser { get; set; }
        public string? ActivityType { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? PreviousStatus { get; set; }
        public string? NewStatus { get; set; }
        public int? ProjectId { get; set; }
        public Project? Project { get; set; }
        public int? JobId { get; set; }
        public Job? Job { get; set; }
        public int? InternshipId { get; set; }
        public Internship? Internship { get; set; }
        public int? CourseId { get; set; }
        public Course? Course { get; set; }
        public int? EventId { get; set; }
        public Event? Event { get; set; }
        public int? LessonId { get; set; }
        public CourseLesson? Lesson { get; set; }
        public int? ProjectApplicationId { get; set; }
        public ProjectApplication? ProjectApplication { get; set; }
        public int? JobApplicationId { get; set; }
        public JobApplication? JobApplication { get; set; }
        public int? InternshipApplicationId { get; set; }
        public InternshipApplication? InternshipApplication { get; set; }
        public int? EnrollmentId { get; set; }
        public CourseEnrollment? Enrollment { get; set; }
        public int? EventRegistrationId { get; set; }
        public EventRegistration? EventRegistration { get; set; }
        public int? OrderId { get; set; }
        public Order? Order { get; set; }
        public int? ChatId { get; set; }
        public Chat? Chat { get; set; }
        public DateTime? CreatedAt { get; set; }
    }
}
