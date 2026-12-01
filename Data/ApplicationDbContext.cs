using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Models;

namespace PharmaDesk.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Medicine> Medicines => Set<Medicine>();
        public DbSet<Address> Addresses => Set<Address>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<PrescriptionReview> PrescriptionReviews => Set<PrescriptionReview>();
        public DbSet<PasswordResetOtp> PasswordResetOtps => Set<PasswordResetOtp>();
        public DbSet<Notification> Notifications => Set<Notification>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Addresses belong to a user. Deleting a user removes their address book.
            builder.Entity<Address>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Orders are kept even if something else changes: never cascade-delete them.
            builder.Entity<Order>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<OrderItem>()
                .HasOne(i => i.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Notifications belong to a user and go away with the user.
            // The index makes "this user's unread / latest notifications" fast.
            builder.Entity<Notification>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Notification>()
                .HasIndex(n => new { n.UserId, n.IsRead });

            // Codes belong to a user and go away with the user
            builder.Entity<PasswordResetOtp>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // One review per order. The unique index is a second safety net:
            // even if two pharmacists clicked at the same moment, only one row can exist.
            builder.Entity<PrescriptionReview>()
                .HasIndex(r => r.OrderId)
                .IsUnique();

            builder.Entity<PrescriptionReview>()
                .HasOne(r => r.Order)
                .WithMany()
                .HasForeignKey(r => r.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // Keep the review history even if a pharmacist account is ever removed
            builder.Entity<PrescriptionReview>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(r => r.PharmacistId)
                .OnDelete(DeleteBehavior.Restrict);

            // Old orders point to medicines, so a medicine row can never be deleted
            builder.Entity<OrderItem>()
                .HasOne(i => i.Medicine)
                .WithMany()
                .HasForeignKey(i => i.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
