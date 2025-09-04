using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using SmartInventorySystem.Models;

namespace SmartInventorySystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
         
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDefaultSchema("Identity");
            modelBuilder.Entity<Category>()
                .ToTable("Categories", schema: "public");

            modelBuilder.Entity<Product>()
                .ToTable("Products", schema: "public");

            modelBuilder.Entity<Order>()
                .ToTable("Orders", schema: "public");

            modelBuilder.Entity<OrderItem>()
                .ToTable("OrderItems", schema: "public");
            
            modelBuilder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.ProfilePictureUrl)
                    .HasDefaultValue("/images/default-avatar.png");
            });
        }
    }
}


