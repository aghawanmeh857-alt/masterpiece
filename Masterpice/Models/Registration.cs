using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Models
{
    [Index(nameof(UserId), nameof(EventId), IsUnique = true)]
    public class EventRegistration
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; }
        public int EventId { get; set; }
        public Event Event { get; set; }
        public int? OrderItemId { get; set; }
        public OrderItem? OrderItem { get; set; }
        public string? Status { get; set; }
        public DateTime? RegisteredAt { get; set; }

        public ICollection<UserActivity> Activities { get; set; }
    }
}
