using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{
    public class Event
    {
        public int Id { get; set; }
        public string? AdminUserId { get; set; }
        public IdentityUser? AdminUser { get; set; }
        public int? CompanyId { get; set; }
        public Company? Company { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public string? DetailsPdfUrl { get; set; }
        public string? Category { get; set; }
        public string? Location { get; set; }
        public string? MeetingUrl { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public decimal? Price { get; set; }
        public int? Capacity { get; set; }
        public string? Status { get; set; }
        public DateTime? CreatedAt { get; set; }

        public ICollection<OrderItem> OrderItems { get; set; }
        public ICollection<EventRegistration> Registrations { get; set; }
        public ICollection<CartItem> CartItems { get; set; }
        public ICollection<FavoriteItem> Favorites { get; set; }
        public ICollection<UserActivity> Activities { get; set; }
    }
}
