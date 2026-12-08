namespace Masterpice.Models
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; }
        public int? CourseId { get; set; }
        public Course? Course { get; set; }
        public int? EventId { get; set; }
        public Event? Event { get; set; }
        public int? InternshipId { get; set; }
        public Internship? Internship { get; set; }
        public string? Title { get; set; }
        public decimal? Price { get; set; }

        public ICollection<CourseEnrollment> CourseEnrollments { get; set; }
        public ICollection<InternshipApplication> InternshipApplications { get; set; }
        public ICollection<EventRegistration> EventRegistrations { get; set; }
    }
}
