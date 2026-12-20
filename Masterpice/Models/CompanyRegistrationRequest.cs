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
    public string? PasswordHash { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
}
