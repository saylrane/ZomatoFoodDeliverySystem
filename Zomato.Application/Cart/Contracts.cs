using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Zomato.Application.Cart
{
    // Requests
    public sealed class AddItemRequest
    {
        public Guid RestaurantId { get; set; }
        public Guid MenuItemId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public sealed class UpdateItemRequest
    {
        public int Quantity { get; set; }
    }

    // Responses
    public sealed class CartItemResponse
    {
        public Guid Id { get; init; }
        public Guid MenuItemId { get; init; }
        public string ItemName { get; init; } = string.Empty;
        public decimal UnitPrice { get; init; }  // snapshot used to compute line total
        public int Quantity { get; init; }
        public decimal LineTotal { get; init; }
    }

    public sealed class CartResponse
    {
        public Guid Id { get; init; }
        public Guid CustomerId { get; init; }
        public Guid RestaurantId { get; init; }
        public IReadOnlyList<CartItemResponse> Items { get; init; } = Array.Empty<CartItemResponse>();

        public decimal Subtotal { get; init; }
        public decimal DeliveryFee { get; init; } // from Restaurant.DeliveryFee or 0
        public decimal Tax { get; init; }         // optional; 0 for now
        public decimal Total { get; init; }       // Subtotal + DeliveryFee + Tax
    }

    // Service
    public interface ICartService
    {
        Task<CartResponse> GetAsync(Guid customerId, Guid restaurantId, CancellationToken ct = default);
        Task<CartResponse> AddItemAsync(Guid customerId, AddItemRequest request, CancellationToken ct = default);
        Task<CartResponse> UpdateItemAsync(Guid customerId, Guid cartItemId, UpdateItemRequest request, CancellationToken ct = default);
        Task<CartResponse> RemoveItemAsync(Guid customerId, Guid cartItemId, CancellationToken ct = default);
        Task ClearAsync(Guid customerId, Guid restaurantId, CancellationToken ct = default);
    }
}

namespace Zomato.Application.Abstractions
{
    using System.Linq;
    using Zomato.Domain.Entities;

    public interface ICartRepository
    {
        Task<Cart?> GetByCustomerAndRestaurantAsync(Guid customerId, Guid restaurantId, CancellationToken ct = default);
        IQueryable<CartItem> ItemsByCart(Guid cartId);
        IQueryable<Cart> CartsByCustomer(Guid customerId);

        Task AddCartAsync(Cart cart, CancellationToken ct = default);
        Task AddItemAsync(CartItem item, CancellationToken ct = default);
        Task<CartItem?> GetItemByIdAsync(Guid cartItemId, CancellationToken ct = default);
        Task RemoveItemAsync(CartItem item, CancellationToken ct = default);
        Task RemoveItemsByCartAsync(Guid cartId, CancellationToken ct = default);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
