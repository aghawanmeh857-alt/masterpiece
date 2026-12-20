using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models;

public sealed class MemberProfile
{
    [Key]
    public string UserId { get; set; } = "";
    [ForeignKey(nameof(UserId))]
    public IdentityUser User { get; set; } = null!;
    [MaxLength(100)]
    public string? Profession { get; set; }
    [MaxLength(150)]
    public string? Location { get; set; }
    [MaxLength(2000)]
    public string? Bio { get; set; }
    [MaxLength(500)]
    public string? Skills { get; set; }
    [MaxLength(500)]
    public string? PortfolioUrl { get; set; }
    [MaxLength(4000)]
    public string? Experience { get; set; }
    [MaxLength(40)]
    public string? Availability { get; set; }
    public bool ProjectUpdates { get; set; } = true;
    public bool CourseUpdates { get; set; } = true;
    public bool CommunityUpdates { get; set; }
}
