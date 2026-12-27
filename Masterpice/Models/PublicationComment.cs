using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models;

[Index(nameof(Kind), nameof(PublicationId), nameof(Id))]
public sealed class PublicationComment
{
    public int Id { get; set; }
    [MaxLength(20)]
    public string Kind { get; set; } = "";
    public int PublicationId { get; set; }
    public string UserId { get; set; } = "";
    public IdentityUser User { get; set; } = null!;
    [MaxLength(100)]
    public string AuthorName { get; set; } = "";
    [MaxLength(1000)]
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
