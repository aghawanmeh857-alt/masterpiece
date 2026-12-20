using Masterpice.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext(options)
    {
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseEnrollment> CourseEnrollments { get; set; }
        public DbSet<UserDocument> UserDocuments { get; set; }
        public DbSet<MemberProfile> MemberProfiles { get; set; }
        public DbSet<Company> Companies { get; set; }
        public DbSet<CompanyRegistrationRequest> CompanyRegistrationRequests { get; set; }
        public DbSet<CourseLesson> CourseLessons { get; set; }
        public DbSet<LessonProgress> LessonProgress { get; set; }

        public DbSet<Project> Projects { get; set; }
        public DbSet<PublicationComment> PublicationComments { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<Internship> Internships { get; set; }
        public DbSet<Event> Events { get; set; }

        public DbSet<ProjectApplication> ProjectApplications { get; set; }
        public DbSet<JobApplication> JobApplications { get; set; }
        public DbSet<InternshipApplication> InternshipApplications { get; set; }
        public DbSet<EventRegistration> EventRegistrations { get; set; }

        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<FavoriteItem> Favorites { get; set; }

        public DbSet<Chat> Chats { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<UserFollow> UserFollows { get; set; }
        public DbSet<UserActivity> UserActivities { get; set; }
        public DbSet<UserNotification> UserNotifications { get; set; }

        internal IQueryable<Company> OwnedCompanies(string userId)
        {
            return Companies.Where(company => company.OwnerUserId == userId)
                .OrderBy(company => company.Name == null || company.Name.Trim() == "")
                .ThenBy(company => company.Id);
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ProjectApplication>().HasIndex(row => row.ProjectId);
            builder.Entity<ProjectApplication>()
                .HasIndex(row => row.ProjectId, "IX_ProjectApplications_SingleAccepted")
                .IsUnique().HasFilter("[Status] = 'Accepted'");

            var saeiModels = builder.Model.GetEntityTypes()
                .Where(entity => entity.ClrType.Namespace == typeof(Course).Namespace);

            foreach (var model in saeiModels)
            {
                foreach (var foreignKey in model.GetForeignKeys())
                {
                    foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
                }
            }

            builder.Entity<UserNotification>().HasOne(row => row.User).WithMany()
                .HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);

        }
    }
}