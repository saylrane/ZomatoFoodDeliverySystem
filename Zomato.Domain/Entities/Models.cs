using System;
using System.Collections.Generic;

namespace Zomato.Domain.Common
{
    public abstract class BaseEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}

namespace Zomato.Domain.Enums
{
    public enum UserRole
    {
        Customer = 0,
        Restaurant = 1,
        Admin = 2
    }

    public enum OrderStatus
    {
        Placed = 0,
        Accepted = 1,
        Preparing = 2,
        Ready = 3,
        Completed = 4,
        Rejected = 5,
        Cancelled = 6
    }
}

namespace Zomato.Domain.Entities
{
    using Zomato.Domain.Common;
    using Zomato.Domain.Enums;

    // 1) Users and Auth
    public class User : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;  // unique
        public string PasswordHash { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Customer;
        public bool IsActive { get; set; } = true;

        // Navigations
        public ICollection<Address> Addresses { get; set; } = new List<Address>();
        public ICollection<Cart> Carts { get; set; } = new List<Cart>();
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        public ICollection<Restaurant> RestaurantsOwned { get; set; } = new List<Restaurant>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }

    // 6) Addresses (Customer)
    public class Address : BaseEntity
    {
        public Guid CustomerId { get; set; } // FK -> User
        public string Label { get; set; } = string.Empty;
        public string Line1 { get; set; } = string.Empty;
        public string? Line2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Zip { get; set; } = string.Empty;

        // Navigations
        public User? Customer { get; set; }
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }

    // 2) Restaurants
    public class Restaurant : BaseEntity
    {
        public Guid OwnerUserId { get; set; } // FK -> User
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? CuisineType { get; set; }
        public string? AddressText { get; set; }
        public string? City { get; set; } // City/Area
        public string? Phone { get; set; }

        public bool IsActive { get; set; } = true;
        public bool IsOpen { get; set; } = true;
        public string? OpeningHoursJson { get; set; } // simple json/text
        public decimal? MinOrderValue { get; set; }
        public decimal? DeliveryFee { get; set; }
        public decimal AvgRating { get; set; }

        // Navigations
        public User? OwnerUser { get; set; }
        public ICollection<MenuCategory> MenuCategories { get; set; } = new List<MenuCategory>();
        public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
        public ICollection<Cart> Carts { get; set; } = new List<Cart>();
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }

    // 3) Menu & Items
    public class MenuCategory : BaseEntity
    {
        public Guid RestaurantId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;

        public Restaurant? Restaurant { get; set; }
        public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    }

    public class MenuItem : BaseEntity
    {
        public Guid RestaurantId { get; set; }
        public Guid? CategoryId { get; set; } // optional null if not in a category

        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public bool IsVeg { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; } = true;

        public Restaurant? Restaurant { get; set; }
        public MenuCategory? Category { get; set; }
        public ICollection<CartItem> InCartItems { get; set; } = new List<CartItem>();
        public ICollection<OrderItem> InOrderItems { get; set; } = new List<OrderItem>();
    }

    // 4) Cart
    public class Cart : BaseEntity
    {
        public Guid CustomerId { get; set; } // FK -> User
        public Guid RestaurantId { get; set; } // enforce one restaurant per cart

        public User? Customer { get; set; }
        public Restaurant? Restaurant { get; set; }
        public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
    }

    public class CartItem : BaseEntity
    {
        public Guid CartId { get; set; }
        public Guid MenuItemId { get; set; }

        public int Quantity { get; set; }
        public decimal? UnitPriceSnapshot { get; set; } // optional snapshot

        public Cart? Cart { get; set; }
        public MenuItem? MenuItem { get; set; }
    }

    // 5) Orders
    public class Order : BaseEntity
    {
        public Guid CustomerId { get; set; } // FK -> User
        public Guid RestaurantId { get; set; }
        public Guid AddressId { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Placed;
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }
        public string? RejectionReason { get; set; }
        public string? CancelReason { get; set; }

        public User? Customer { get; set; }
        public Restaurant? Restaurant { get; set; }
        public Address? Address { get; set; }
        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }

    public class OrderItem : BaseEntity
    {
        public Guid OrderId { get; set; }
        public Guid? MenuItemId { get; set; } // nullable snapshot
        public string ItemNameSnapshot { get; set; } = string.Empty;
        public decimal UnitPriceSnapshot { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }

        public Order? Order { get; set; }
        public MenuItem? MenuItem { get; set; }
    }

    // 7) Reviews & Ratings
    public class Review : BaseEntity
    {
        public Guid OrderId { get; set; }
        public Guid CustomerId { get; set; } // FK -> User
        public Guid RestaurantId { get; set; }

        public int Rating { get; set; } // 1-5
        public string? Comment { get; set; }

        public Order? Order { get; set; }
        public User? Customer { get; set; }
        public Restaurant? Restaurant { get; set; }
    }
}
