using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;

namespace Zomato.Application.Cart
{
    public sealed class CartService : ICartService
    {
        private readonly ICartRepository _cartRepo;
        private readonly IMenuRepository _menuRepo;
        private readonly IRestaurantRepository _restaurantRepo;

        public CartService(ICartRepository cartRepo, IMenuRepository menuRepo, IRestaurantRepository restaurantRepo)
        {
            _cartRepo = cartRepo;
            _menuRepo = menuRepo;
            _restaurantRepo = restaurantRepo;
        }

        public async Task<CartResponse> GetAsync(Guid customerId, Guid restaurantId, CancellationToken ct = default)
        {
            var cart = await _cartRepo.GetByCustomerAndRestaurantAsync(customerId, restaurantId, ct);
            if (cart is null)
            {
                return new CartResponse
                {
                    Id = Guid.Empty,
                    CustomerId = customerId,
                    RestaurantId = restaurantId,
                    Items = Array.Empty<CartItemResponse>(),
                    Subtotal = 0,
                    DeliveryFee = (await _restaurantRepo.GetByIdAsync(restaurantId, ct))?.DeliveryFee ?? 0,
                    Tax = 0,
                    Total = (await _restaurantRepo.GetByIdAsync(restaurantId, ct))?.DeliveryFee ?? 0
                };
            }

            return Map(cart, await _restaurantRepo.GetByIdAsync(restaurantId, ct));
        }

        public async Task<CartResponse> AddItemAsync(Guid customerId, AddItemRequest request, CancellationToken ct = default)
        {
            if (request.Quantity <= 0)
                throw new InvalidOperationException("Quantity must be greater than zero.");

            // Enforce one-restaurant cart: if any existing cart for other restaurant has items -> conflict
            var existingCarts = _cartRepo.CartsByCustomer(customerId).ToList();
            var otherCartWithItems = existingCarts
                .FirstOrDefault(c => c.RestaurantId != request.RestaurantId
                                     && _cartRepo.ItemsByCart(c.Id).Any());

            if (otherCartWithItems != null)
                throw new InvalidOperationException("Cross-restaurant cart not allowed.");

            // Validate restaurant and availability
            var restaurant = await _restaurantRepo.GetByIdAsync(request.RestaurantId, ct)
                              ?? throw new KeyNotFoundException("Restaurant not found");

            if (!restaurant.IsActive || !restaurant.IsOpen)
                throw new InvalidOperationException("Restaurant is not accepting orders.");

            var menuItem = await _menuRepo.GetItemByIdAsync(request.MenuItemId, ct)
                           ?? throw new KeyNotFoundException("Menu item not found");

            if (menuItem.RestaurantId != request.RestaurantId)
                throw new InvalidOperationException("Menu item does not belong to this restaurant.");

            if (!menuItem.IsAvailable)
                throw new InvalidOperationException("Item is unavailable.");

            // Get or create cart
            var cart = await _cartRepo.GetByCustomerAndRestaurantAsync(customerId, request.RestaurantId, ct);
            if (cart is null)
            {
                cart = new Domain.Entities.Cart
                {
                    CustomerId = customerId,
                    RestaurantId = request.RestaurantId
                };
                await _cartRepo.AddCartAsync(cart, ct);
            }

            // Try find existing cart item
            var existingItem = _cartRepo.ItemsByCart(cart.Id).FirstOrDefault(i => i.MenuItemId == request.MenuItemId);

            if (existingItem is null)
            {
                var newItem = new CartItem
                {
                    CartId = cart.Id,
                    MenuItemId = request.MenuItemId,
                    Quantity = request.Quantity,
                    UnitPriceSnapshot = menuItem.Price
                };
                await _cartRepo.AddItemAsync(newItem, ct);
            }
            else
            {
                existingItem.Quantity += request.Quantity;
                if (existingItem.UnitPriceSnapshot is null)
                {
                    existingItem.UnitPriceSnapshot = menuItem.Price; // backfill snapshot
                }
            }

            await _cartRepo.SaveChangesAsync(ct);

            // Re-fetch for accurate items
            cart = await _cartRepo.GetByCustomerAndRestaurantAsync(customerId, request.RestaurantId, ct);
            return Map(cart!, restaurant);
        }

        public async Task<CartResponse> UpdateItemAsync(Guid customerId, Guid cartItemId, UpdateItemRequest request, CancellationToken ct = default)
        {
            var item = await _cartRepo.GetItemByIdAsync(cartItemId, ct)
                       ?? throw new KeyNotFoundException("Cart item not found");

            // Ensure the item belongs to the caller
            if (item.Cart is null)
                throw new KeyNotFoundException("Cart not found for item.");

            if (item.Cart.CustomerId != customerId)
                throw new UnauthorizedAccessException("Cannot modify another user's cart item.");

            if (request.Quantity <= 0)
            {
                await _cartRepo.RemoveItemAsync(item, ct);
            }
            else
            {
                item.Quantity = request.Quantity;
                if (item.UnitPriceSnapshot is null)
                {
                    var menuItem = await _menuRepo.GetItemByIdAsync(item.MenuItemId, ct);
                    if (menuItem != null) item.UnitPriceSnapshot = menuItem.Price;
                }
            }

            await _cartRepo.SaveChangesAsync(ct);

            var cart = await _cartRepo.GetByCustomerAndRestaurantAsync(item.Cart.CustomerId, item.Cart.RestaurantId, ct);
            var restaurant = await _restaurantRepo.GetByIdAsync(item.Cart.RestaurantId, ct);
            return Map(cart!, restaurant);
        }

        public async Task<CartResponse> RemoveItemAsync(Guid customerId, Guid cartItemId, CancellationToken ct = default)
        {
            var item = await _cartRepo.GetItemByIdAsync(cartItemId, ct)
                       ?? throw new KeyNotFoundException("Cart item not found");

            if (item.Cart is null)
                throw new KeyNotFoundException("Cart not found for item.");

            if (item.Cart.CustomerId != customerId)
                throw new UnauthorizedAccessException("Cannot modify another user's cart.");

            var restaurantId = item.Cart.RestaurantId;

            await _cartRepo.RemoveItemAsync(item, ct);
            await _cartRepo.SaveChangesAsync(ct);

            var cart = await _cartRepo.GetByCustomerAndRestaurantAsync(customerId, restaurantId, ct);
            var restaurant = await _restaurantRepo.GetByIdAsync(restaurantId, ct);
            return cart is null ? EmptyCart(customerId, restaurantId, restaurant) : Map(cart, restaurant);
        }

        public async Task ClearAsync(Guid customerId, Guid restaurantId, CancellationToken ct = default)
        {
            var cart = await _cartRepo.GetByCustomerAndRestaurantAsync(customerId, restaurantId, ct);
            if (cart is null) return;

            await _cartRepo.RemoveItemsByCartAsync(cart.Id, ct);
            await _cartRepo.SaveChangesAsync(ct);
        }

        // Mapping helpers

        private static CartResponse Map(Domain.Entities.Cart cart, Restaurant? restaurant)
        {
            var items = cart.Items.Select(i =>
            {
                var unit = i.UnitPriceSnapshot ?? 0m;
                return new CartItemResponse
                {
                    Id = i.Id,
                    MenuItemId = i.MenuItemId,
                    ItemName = string.Empty, // optional enhancement: include MenuItem name via join if needed
                    UnitPrice = unit,
                    Quantity = i.Quantity,
                    LineTotal = unit * i.Quantity
                };
            }).ToArray();

            var subtotal = items.Sum(x => x.LineTotal);
            var delivery = restaurant?.DeliveryFee ?? 0m;
            var tax = 0m;
            var total = subtotal + delivery + tax;

            return new CartResponse
            {
                Id = cart.Id,
                CustomerId = cart.CustomerId,
                RestaurantId = cart.RestaurantId,
                Items = items,
                Subtotal = subtotal,
                DeliveryFee = delivery,
                Tax = tax,
                Total = total
            };
        }

        private static CartResponse EmptyCart(Guid customerId, Guid restaurantId, Restaurant? restaurant) => new CartResponse
        {
            Id = Guid.Empty,
            CustomerId = customerId,
            RestaurantId = restaurantId,
            Items = Array.Empty<CartItemResponse>(),
            Subtotal = 0,
            DeliveryFee = restaurant?.DeliveryFee ?? 0,
            Tax = 0,
            Total = restaurant?.DeliveryFee ?? 0
        };
    }
}
