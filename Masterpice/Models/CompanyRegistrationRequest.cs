using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models;

[Index(nameof(NormalizedEmail), IsUnique = true)]
public sealed class CompanyRegistrationRequest
{
    public int Id { get; set; }
    [MaxLength(256)] public string Email { get; set; } = "";
    [MaxLength(256)] public string NormalizedEmail { get; set; } = "";
    [MaxLength(200)] public string CompanyName { get; set; } = "";
    [MaxLength(80)] public string? Industry { get; set; }
    [MaxLength(100)] public string? Address { get; set; }
    [MaxLength(30)] public string? Phone { get; set; }
    [MaxLength(240)] public string? WebsiteUrl { get; set; }
    [MaxLength(120)] public string? ContactPerson { get; set; }
    [MaxLength(1200)] public string? Description { get; set; }
    // Requests sent before the commercial register became mandatory have no file.
    [MaxLength(40)] public string? CommercialRegisterFile { get; set; }
    [MaxLength(180)] public string? CommercialRegisterName { get; set; }
    public long? CommercialRegisterSize { get; set; }
    public string? PasswordHash { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
