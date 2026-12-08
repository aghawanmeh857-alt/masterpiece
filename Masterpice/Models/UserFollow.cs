using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models
{
    [Index(nameof(FollowerUserId), nameof(FollowedUserId), IsUnique = true)]
    public class UserFollow
    {
        public int Id { get; set; }
        public string FollowerUserId { get; set; } = string.Empty;
        public IdentityUser FollowerUser { get; set; }
        public string FollowedUserId { get; set; } = string.Empty;
        public IdentityUser FollowedUser { get; set; }
        public DateTime? CreatedAt { get; set; }
    }
}
