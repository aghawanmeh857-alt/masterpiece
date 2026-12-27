namespace Masterpice.Models
{
    public class Internship
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public Company Company { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? PublisherDetails { get; set; }
        public string? ImageUrl { get; set; }
        public string? DetailsPdfUrl { get; set; }
        public string? Category { get; set; }
        public string? Skills { get; set; }
        public string? WorkMode { get; set; }
        public string? Location { get; set; }
        public int? DurationMonths { get; set; }
        public decimal? Price { get; set; }
        public decimal? MonthlyStipend { get; set; }
        public DateTime? Deadline { get; set; }
        public string? Status { get; set; }
        public DateTime? CreatedAt { get; set; }

        public ICollection<OrderItem> OrderItems { get; set; }
        public ICollection<InternshipApplication> Applications { get; set; }
        public ICollection<CartItem> CartItems { get; set; }
        public ICollection<FavoriteItem> Favorites { get; set; }
        public ICollection<UserActivity> Activities { get; set; }
    }
}
