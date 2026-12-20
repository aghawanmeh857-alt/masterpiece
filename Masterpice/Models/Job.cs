namespace Masterpice.Models
{
    public class Job
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public Company Company { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? PublisherDetails { get; set; }
        public string? ImageUrl { get; set; }
        public string? DetailsPdfUrl { get; set; }
        public string? Category { get; set; }
        public string? Skills { get; set; }
        public string? WorkMode { get; set; }
        public string? EmploymentType { get; set; }
        public string? ExperienceLevel { get; set; }
        public string? Location { get; set; }
        public decimal? Salary { get; set; }
        public DateTime? Deadline { get; set; }
        public string? Status { get; set; }
        public DateTime? CreatedAt { get; set; }

        public ICollection<JobApplication> Applications { get; set; }
        public ICollection<FavoriteItem> Favorites { get; set; }
        public ICollection<UserActivity> Activities { get; set; }
    }
}
