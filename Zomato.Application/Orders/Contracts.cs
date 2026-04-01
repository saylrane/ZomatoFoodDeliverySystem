using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Zomato.Domain.Enums;

namespace Zomato.Application.Orders
{
    // Requests
    public sealed class PlaceOrderRequest
    {
        public Guid RestaurantId { get; set; }
        public Guid AddressId { get; set; }
        // Optionally allow direct items placing later; for MVP, we place from Cart for this restaurant
    }

    public sealed class CancelOrderRequest
    {
        public string? Reason { get; set; }
    }

    public sealed class RejectOrderRequest
    {
        public string? Reason { get; set; }
    }

    // Responses (summaries and details)
    public sealed class OrderItemDto
    {
        public Guid Id { get; init; }
        public Guid? MenuItemId { get; init; }
        public string ItemName { get; init; } = string.Empty;
        public decimal UnitPrice { get; init; }
        public int Quantity { get; init; }
        public decimal LineTotal { get; init; }
    }

    public class OrderSummary
    {
        public Guid Id { get; init; }
        public Guid RestaurantId { get; init; }
        public Guid AddressId { get; init; }
        public OrderStatus Status { get; init; }
        public decimal Subtotal { get; init; }
        public decimal DeliveryFee { get; init; }
        public decimal Total { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    public sealed class OrderDetail : OrderSummary
    {
        public IReadOnlyList<OrderItemDto> Items { get; init; } = Array.Empty<OrderItemDto>();
    }

    // Paging for listings
    public sealed class OrderSearchRequest
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public OrderStatus? Status { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
    }

    public sealed class PagedOrders
    {
        public int PageNumber { get; init; }
        public int PageSize { get; init; }
        public int TotalCount { get; init; }
        public IReadOnlyList<OrderSummary> Items { get; init; } = Array.Empty<OrderSummary>();
    }

    // Service
    public interface IOrderService
    {
        // Customer
        Task<OrderDetail> PlaceAsync(Guid customerId, PlaceOrderRequest request, CancellationToken ct = default);
        Task<OrderDetail?> GetByIdForCustomerAsync(Guid customerId, Guid orderId, CancellationToken ct = default);
        Task<PagedOrders> ListForCustomerAsync(Guid customerId, OrderSearchRequest request, CancellationToken ct = default);
        Task<OrderDetail> CancelAsync(Guid customerId, Guid orderId, CancelOrderRequest request, CancellationToken ct = default);

        // Restaurant
        Task<OrderDetail?> GetByIdForRestaurantAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default);
        Task<PagedOrders> ListForRestaurantAsync(Guid ownerUserId, bool isAdmin, Guid restaurantId, OrderSearchRequest request, CancellationToken ct = default);
        Task<OrderDetail> AcceptAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default);
        Task<OrderDetail> RejectAsync(Guid ownerUserId, bool isAdmin, Guid orderId, RejectOrderRequest request, CancellationToken ct = default);
        Task<OrderDetail> MarkPreparingAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default);
        Task<OrderDetail> MarkReadyAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default);
        Task<OrderDetail> MarkCompletedAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default);
    }
}

namespace Zomato.Application.Abstractions
{
    using System.Linq;
    using Zomato.Domain.Entities;

    public interface IOrderRepository
    {
        Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
        IQueryable<Order> OrdersByCustomer(Guid customerId);
        IQueryable<Order> OrdersByRestaurant(Guid restaurantId);
        Task AddAsync(Order order, CancellationToken ct = default);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
