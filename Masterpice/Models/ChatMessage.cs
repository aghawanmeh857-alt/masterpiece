using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }
        public int ChatId { get; set; }
        public Chat Chat { get; set; }
        public string SenderUserId { get; set; } = string.Empty;
        public IdentityUser SenderUser { get; set; }
        public string? MessageContent { get; set; }
        public string? AttachedFileUrl { get; set; }
        public string? MessageType { get; set; }
        public string? CallStatus { get; set; }
        public string? CallRoomUrl { get; set; }
        public int? CallTimeSeconds { get; set; }
        public DateTime? SentAt { get; set; }
        public DateTime? ReadAt { get; set; }
    }
}
