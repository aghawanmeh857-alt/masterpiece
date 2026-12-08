using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models
{
    [Index(nameof(UserId), nameof(JobId), IsUnique = true)]
    public class JobApplication
    {
        public int Id { get; set; }
        public int JobId { get; set; }
        public Job Job { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Location { get; set; }
        public decimal? ExperienceYears { get; set; }
        public string? CoverLetter { get; set; }
        public string? PortfolioUrl { get; set; }
        public string? ResumeUrl { get; set; }
        public string? Status { get; set; }
        public string? ReviewedByUserId { get; set; }
        public IdentityUser? ReviewedByUser { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime? AppliedAt { get; set; }

        public ICollection<UserActivity> Activities { get; set; }
    }
}
