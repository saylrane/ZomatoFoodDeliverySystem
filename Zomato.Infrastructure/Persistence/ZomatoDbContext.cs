using Microsoft.EntityFrameworkCore;
using Zomato.Domain.Entities;

namespace Zomato.Infrastructure.Persistence
{
    public class ZomatoDbContext : DbContext
    {
        public ZomatoDbContext(DbContextOptions<ZomatoDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Restaurant> Restaurants => Set<Restaurant>();
        public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
        public DbSet<MenuItem> MenuItems => Set<MenuItem>();
        public DbSet<Cart> Carts => Set<Cart>();
        public DbSet<CartItem> CartItems => Set<CartItem>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Address> Addresses => Set<Address>();
        public DbSet<Review> Reviews => Set<Review>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User
            modelBuilder.Entity<User>(e =>
            {
                e.HasIndex(x => x.Email).IsUnique();
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.Property(x => x.Email).HasMaxLength(200).IsRequired();
                e.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            });

            // Address
            modelBuilder.Entity<Address>(e =>
            {
                e.Property(x => x.Label).HasMaxLength(100);
                e.Property(x => x.Line1).HasMaxLength(300).IsRequired();
                e.Property(x => x.Line2).HasMaxLength(300);
                e.Property(x => x.City).HasMaxLength(100).IsRequired();
                e.Property(x => x.State).HasMaxLength(100).IsRequired();
                e.Property(x => x.Zip).HasMaxLength(20).IsRequired();

                e.HasOne(a => a.Customer)
                    .WithMany(u => u.Addresses)
                    .HasForeignKey(a => a.CustomerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Restaurant
            modelBuilder.Entity<Restaurant>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.Property(x => x.Description).HasMaxLength(1000);
                e.Property(x => x.CuisineType).HasMaxLength(100);
                e.Property(x => x.AddressText).HasMaxLength(500);
                e.Property(x => x.City).HasMaxLength(100);
                e.Property(x => x.Phone).HasMaxLength(20);
                e.Property(x => x.OpeningHoursJson).HasMaxLength(2000);
                e.Property(x => x.MinOrderValue).HasPrecision(18, 2);
                e.Property(x => x.DeliveryFee).HasPrecision(18, 2);
                e.Property(x => x.AvgRating).HasPrecision(3, 2);

                e.HasOne(r => r.OwnerUser)
                    .WithMany(u => u.RestaurantsOwned)
                    .HasForeignKey(r => r.OwnerUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(r => r.MenuCategories)
                    .WithOne(mc => mc.Restaurant)
                    .HasForeignKey(mc => mc.RestaurantId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasMany(r => r.MenuItems)
                    .WithOne(mi => mi.Restaurant)
                    .HasForeignKey(mi => mi.RestaurantId)
                    .OnDelete(DeleteBehavior.Restrict); // avoid multiple cascade paths

                e.HasMany(r => r.Carts)
                    .WithOne(c => c.Restaurant)
                    .HasForeignKey(c => c.RestaurantId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(r => r.Orders)
                    .WithOne(o => o.Restaurant)
                    .HasForeignKey(o => o.RestaurantId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(r => r.Reviews)
                    .WithOne(rv => rv.Restaurant)
                    .HasForeignKey(rv => rv.RestaurantId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // MenuCategory
            modelBuilder.Entity<MenuCategory>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.Property(x => x.SortOrder).HasDefaultValue(0);
                e.Property(x => x.IsActive).HasDefaultValue(true);

                e.HasMany(mc => mc.MenuItems)
                    .WithOne(mi => mi.Category)
                    .HasForeignKey(mi => mi.CategoryId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // MenuItem
            modelBuilder.Entity<MenuItem>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.Property(x => x.Description).HasMaxLength(1000);
                e.Property(x => x.Price).HasPrecision(18, 2);
                e.Property(x => x.ImageUrl).HasMaxLength(500);
                e.Property(x => x.IsAvailable).HasDefaultValue(true);
            });

            // Cart
            modelBuilder.Entity<Cart>(e =>
            {
                e.HasIndex(x => new { x.CustomerId, x.RestaurantId });

                e.HasOne(c => c.Customer)
                    .WithMany(u => u.Carts)
                    .HasForeignKey(c => c.CustomerId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(c => c.Restaurant)
                    .WithMany(r => r.Carts)
                    .HasForeignKey(c => c.RestaurantId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(c => c.Items)
                    .WithOne(i => i.Cart)
                    .HasForeignKey(i => i.CartId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // CartItem
            modelBuilder.Entity<CartItem>(e =>
            {
                e.Property(x => x.UnitPriceSnapshot).HasPrecision(18, 2);
            });

            // Order
            modelBuilder.Entity<Order>(e =>
            {
                e.Property(x => x.Subtotal).HasPrecision(18, 2);
                e.Property(x => x.DeliveryFee).HasPrecision(18, 2);
                e.Property(x => x.Total).HasPrecision(18, 2);
                e.Property(x => x.RejectionReason).HasMaxLength(500);
                e.Property(x => x.CancelReason).HasMaxLength(500);

                e.HasOne(o => o.Customer)
                    .WithMany(u => u.Orders)
                    .HasForeignKey(o => o.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(o => o.Restaurant)
                    .WithMany(r => r.Orders)
                    .HasForeignKey(o => o.RestaurantId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(o => o.Address)
                    .WithMany(a => a.Orders)
                    .HasForeignKey(o => o.AddressId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(o => o.Items)
                    .WithOne(oi => oi.Order)
                    .HasForeignKey(oi => oi.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasMany(o => o.Reviews)
                    .WithOne(rv => rv.Order)
                    .HasForeignKey(rv => rv.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // OrderItem
            modelBuilder.Entity<OrderItem>(e =>
            {
                e.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
                e.Property(x => x.UnitPriceSnapshot).HasPrecision(18, 2);
                e.Property(x => x.LineTotal).HasPrecision(18, 2);
            });

            // Review
            modelBuilder.Entity<Review>(e =>
            {
                e.Property(x => x.Rating).IsRequired();
                e.Property(x => x.Comment).HasMaxLength(1000);

                e.HasOne(rv => rv.Customer)
                    .WithMany(u => u.Reviews)
                    .HasForeignKey(rv => rv.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(rv => rv.Restaurant)
                    .WithMany(r => r.Reviews)
                    .HasForeignKey(rv => rv.RestaurantId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasIndex(x => new { x.OrderId, x.CustomerId, x.RestaurantId }).IsUnique();
            });
        }
    }
}
