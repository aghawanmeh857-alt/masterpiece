using Microsoft.AspNetCore.Identity;

namespace Masterpice.Models
{
    public class Company
    {
        public int Id { get; set; }
        public string OwnerUserId { get; set; } = string.Empty;
        public IdentityUser OwnerUser { get; set; }
        public string? Name { get; set; }
        public string? Industry { get; set; }
        public string? ContactPerson { get; set; }
        public string? Description { get; set; }
        public string? LogoUrl { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? WebsiteUrl { get; set; }
        public string? Address { get; set; }

        public ICollection<Course> Courses { get; set; }
        public ICollection<Job> Jobs { get; set; }
        public ICollection<Internship> Internships { get; set; }
        public ICollection<Event> Events { get; set; }
    }
}
