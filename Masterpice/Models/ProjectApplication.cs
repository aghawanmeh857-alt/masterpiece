using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models
{
    [Index(nameof(UserId), nameof(ProjectId), IsUnique = true)]
    public class ProjectApplication
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public Project Project { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? CoverLetter { get; set; }
        public string? Experience { get; set; }
        public string? PortfolioUrl { get; set; }
        public string? ResumeUrl { get; set; }
        public decimal? ProposedAmount { get; set; }
        public string? Status { get; set; }
        public string? ReviewedByUserId { get; set; }
        public IdentityUser? ReviewedByUser { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public DateTime? AppliedAt { get; set; }

        public ICollection<UserActivity> Activities { get; set; }
    }
}
