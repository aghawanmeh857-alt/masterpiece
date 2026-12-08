using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{
    public class Chat
    {
        public int Id { get; set; }
        public string FirstUserId { get; set; } = string.Empty;
        public IdentityUser FirstUser { get; set; }
        public string SecondUserId { get; set; } = string.Empty;
        public IdentityUser SecondUser { get; set; }
        public int? ProjectId { get; set; }
        public Project? Project { get; set; }
        public DateTime? CreatedAt { get; set; }

        public ICollection<ChatMessage> Messages { get; set; }
        public ICollection<UserActivity> Activities { get; set; }
    }
}
