using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models;

[Index(nameof(UserId), nameof(ReadAt))]
[Index(nameof(UserId), nameof(Id))]
public sealed class UserNotification
{
    public int Id { get; set; }
    [MaxLength(450)]
    public string UserId { get; set; } = "";
    public IdentityUser User { get; set; } = null!;
    [MaxLength(120)]
    public string Title { get; set; } = "";
    [MaxLength(300)]
    public string Message { get; set; } = "";
    [MaxLength(400)]
    public string Link { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset? MeetingAt { get; set; }
}
