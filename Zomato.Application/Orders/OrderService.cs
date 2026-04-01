using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Zomato.Application.Abstractions;
using Zomato.Application.Orders;
using Zomato.Domain.Entities;
using Zomato.Domain.Enums;

namespace Zomato.Application.Orders
{
    public sealed class OrderService : IOrderService
    {
        private readonly IOrderRepository _orders;
        private readonly ICartRepository _carts;
        private readonly IMenuRepository _menu;
        private readonly IRestaurantRepository _restaurants;
        private readonly IAddressRepository _addresses;

        public OrderService(
            IOrderRepository orders,
            ICartRepository carts,
            IMenuRepository menu,
            IRestaurantRepository restaurants,
            IAddressRepository addresses)
        {
            _orders = orders;
            _carts = carts;
            _menu = menu;
            _restaurants = restaurants;
            _addresses = addresses;
        }

        // CUSTOMER

        public async Task<OrderDetail> PlaceAsync(Guid customerId, PlaceOrderRequest request, CancellationToken ct = default)
        {
            // Validate restaurant
            var restaurant = await _restaurants.GetByIdAsync(request.RestaurantId, ct)
                             ?? throw new KeyNotFoundException("Restaurant not found");
            if (!restaurant.IsActive || !restaurant.IsOpen)
                throw new InvalidOperationException("Restaurant is not accepting orders.");

            // Validate address ownership
            var addr = await _addresses.GetByIdAsync(request.AddressId, ct)
                       ?? throw new KeyNotFoundException("Address not found");
            if (addr.CustomerId != customerId)
                throw new UnauthorizedAccessException("Address does not belong to the user.");

            // Load cart for this restaurant
            var cart = await _carts.GetByCustomerAndRestaurantAsync(customerId, request.RestaurantId, ct)
                       ?? throw new InvalidOperationException("Cart is empty.");
            if (cart.Items.Count == 0)
                throw new InvalidOperationException("Cart has no items.");

            // Build order + snapshot items
            var order = new Order
            {
                CustomerId = customerId,
                RestaurantId = request.RestaurantId,
                AddressId = request.AddressId,
                Status = OrderStatus.Placed
            };

            decimal subtotal = 0m;

            foreach (var ci in cart.Items)
            {
                // Get current menu item for name if needed
                var mi = await _menu.GetItemByIdAsync(ci.MenuItemId, ct);
                var unit = ci.UnitPriceSnapshot ?? mi?.Price ?? 0m;
                var name = mi?.Name ?? "Item";

                var oi = new OrderItem
                {
                    MenuItemId = mi?.Id, // snapshot link is optional
                    ItemNameSnapshot = name,
                    UnitPriceSnapshot = unit,
                    Quantity = ci.Quantity,
                    LineTotal = unit * ci.Quantity
                };
                order.Items.Add(oi);
                subtotal += oi.LineTotal;
            }

            order.Subtotal = subtotal;
            order.DeliveryFee = restaurant.DeliveryFee ?? 0m;
            order.Total = order.Subtotal + order.DeliveryFee;

            await _orders.AddAsync(order, ct);

            // Clear cart after placing
            await _carts.RemoveItemsByCartAsync(cart.Id, ct);

            // Save both
            await _orders.SaveChangesAsync(ct);
            await _carts.SaveChangesAsync(ct);

            return ToDetail(order);
        }

        public async Task<OrderDetail?> GetByIdForCustomerAsync(Guid customerId, Guid orderId, CancellationToken ct = default)
        {
            var o = await _orders.GetByIdAsync(orderId, ct);
            if (o is null || o.CustomerId != customerId) return null;
            return ToDetail(o);
        }

        public async Task<PagedOrders> ListForCustomerAsync(Guid customerId, OrderSearchRequest request, CancellationToken ct = default)
        {
            if (request.PageNumber <= 0) request.PageNumber = 1;
            if (request.PageSize <= 0 || request.PageSize > 100) request.PageSize = 20;

            var q = _orders.OrdersByCustomer(customerId);
            if (request.Status.HasValue) q = q.Where(o => o.Status == request.Status.Value);
            if (request.FromUtc.HasValue) q = q.Where(o => o.CreatedAt >= request.FromUtc.Value);
            if (request.ToUtc.HasValue) q = q.Where(o => o.CreatedAt <= request.ToUtc.Value);

            q = q.OrderByDescending(o => o.CreatedAt);

            var total = q.Count();
            var items = q.Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize)
                .Select(ToSummary).ToList();

            return new PagedOrders
            {
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = total,
                Items = items
            };
        }

        public async Task<OrderDetail> CancelAsync(Guid customerId, Guid orderId, CancelOrderRequest request, CancellationToken ct = default)
        {
            var o = await _orders.GetByIdAsync(orderId, ct) ?? throw new KeyNotFoundException("Order not found");
            if (o.CustomerId != customerId) throw new UnauthorizedAccessException("Not your order.");

            // Only allowed before Accepted
            if (o.Status != OrderStatus.Placed)
                throw new InvalidOperationException("Order cannot be cancelled at this stage.");

            o.Status = OrderStatus.Cancelled;
            o.CancelReason = request.Reason;
            o.UpdatedAt = DateTime.UtcNow;

            await _orders.SaveChangesAsync(ct);
            return ToDetail(o);
        }

        // RESTAURANT

        public async Task<OrderDetail?> GetByIdForRestaurantAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default)
        {
            var o = await _orders.GetByIdAsync(orderId, ct);
            if (o is null) return null;

            var r = await _restaurants.GetByIdAsync(o.RestaurantId, ct);
            if (r is null) return null;

            if (!isAdmin && r.OwnerUserId != ownerUserId) return null;

            return ToDetail(o);
        }

        public async Task<PagedOrders> ListForRestaurantAsync(Guid ownerUserId, bool isAdmin, Guid restaurantId, OrderSearchRequest request, CancellationToken ct = default)
        {
            if (request.PageNumber <= 0) request.PageNumber = 1;
            if (request.PageSize <= 0 || request.PageSize > 100) request.PageSize = 20;

            var r = await _restaurants.GetByIdAsync(restaurantId, ct)
                    ?? throw new KeyNotFoundException("Restaurant not found");
            if (!isAdmin && r.OwnerUserId != ownerUserId)
                throw new UnauthorizedAccessException("You do not own this restaurant");

            var q = _orders.OrdersByRestaurant(restaurantId);
            if (request.Status.HasValue) q = q.Where(o => o.Status == request.Status.Value);
            if (request.FromUtc.HasValue) q = q.Where(o => o.CreatedAt >= request.FromUtc.Value);
            if (request.ToUtc.HasValue) q = q.Where(o => o.CreatedAt <= request.ToUtc.Value);

            q = q.OrderByDescending(o => o.CreatedAt);

            var total = q.Count();
            var items = q.Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize)
                .Select(ToSummary).ToList();

            return new PagedOrders
            {
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = total,
                Items = items
            };
        }

        public async Task<OrderDetail> AcceptAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default)
            => await Transition(ownerUserId, isAdmin, orderId, OrderStatus.Accepted, allowedFrom: new[] { OrderStatus.Placed }, ct);

        public async Task<OrderDetail> RejectAsync(Guid ownerUserId, bool isAdmin, Guid orderId, RejectOrderRequest request, CancellationToken ct = default)
        {
            var detail = await Transition(ownerUserId, isAdmin, orderId, OrderStatus.Rejected, allowedFrom: new[] { OrderStatus.Placed }, ct);
            var o = await _orders.GetByIdAsync(orderId, ct);
            if (o != null)
            {
                o.RejectionReason = request.Reason;
                await _orders.SaveChangesAsync(ct);
            }
            return detail;
        }

        public async Task<OrderDetail> MarkPreparingAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default)
            => await Transition(ownerUserId, isAdmin, orderId, OrderStatus.Preparing, allowedFrom: new[] { OrderStatus.Accepted }, ct);

        public async Task<OrderDetail> MarkReadyAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default)
            => await Transition(ownerUserId, isAdmin, orderId, OrderStatus.Ready, allowedFrom: new[] { OrderStatus.Preparing }, ct);

        public async Task<OrderDetail> MarkCompletedAsync(Guid ownerUserId, bool isAdmin, Guid orderId, CancellationToken ct = default)
            => await Transition(ownerUserId, isAdmin, orderId, OrderStatus.Completed, allowedFrom: new[] { OrderStatus.Ready }, ct);

        // Helpers

        private async Task<OrderDetail> Transition(Guid ownerUserId, bool isAdmin, Guid orderId, OrderStatus to, OrderStatus[] allowedFrom, CancellationToken ct)
        {
            var o = await _orders.GetByIdAsync(orderId, ct) ?? throw new KeyNotFoundException("Order not found");
            var r = await _restaurants.GetByIdAsync(o.RestaurantId, ct) ?? throw new KeyNotFoundException("Restaurant not found");
            if (!isAdmin && r.OwnerUserId != ownerUserId)
                throw new UnauthorizedAccessException("You do not own this restaurant");

            if (!allowedFrom.Contains(o.Status))
                throw new InvalidOperationException($"Invalid transition from {o.Status} to {to}");

            if (o.Status is OrderStatus.Completed or OrderStatus.Rejected or OrderStatus.Cancelled)
                throw new InvalidOperationException("Order is finalized.");

            o.Status = to;
            o.UpdatedAt = DateTime.UtcNow;
            await _orders.SaveChangesAsync(ct);

            return ToDetail(o);
        }

        private static OrderSummary ToSummary(Order o) => new OrderSummary
        {
            Id = o.Id,
            RestaurantId = o.RestaurantId,
            AddressId = o.AddressId,
            Status = o.Status,
            Subtotal = o.Subtotal,
            DeliveryFee = o.DeliveryFee,
            Total = o.Total,
            CreatedAt = o.CreatedAt
        };

        private static OrderDetail ToDetail(Order o) => new OrderDetail
        {
            Id = o.Id,
            RestaurantId = o.RestaurantId,
            AddressId = o.AddressId,
            Status = o.Status,
            Subtotal = o.Subtotal,
            DeliveryFee = o.DeliveryFee,
            Total = o.Total,
            CreatedAt = o.CreatedAt,
            Items = o.Items.Select(i => new OrderItemDto
            {
                Id = i.Id,
                MenuItemId = i.MenuItemId,
                ItemName = i.ItemNameSnapshot,
                UnitPrice = i.UnitPriceSnapshot,
                Quantity = i.Quantity,
                LineTotal = i.LineTotal
            }).ToArray()
        };
    }
}
