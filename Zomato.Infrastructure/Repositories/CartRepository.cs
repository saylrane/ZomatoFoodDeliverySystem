using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;
using Zomato.Infrastructure.Persistence;

namespace Zomato.Infrastructure.Repositories
{
    public class CartRepository : ICartRepository
    {
        private readonly ZomatoDbContext _db;

        public CartRepository(ZomatoDbContext db)
        {
            _db = db;
        }

        public async Task<Cart?> GetByCustomerAndRestaurantAsync(Guid customerId, Guid restaurantId, CancellationToken ct = default)
        {
            return await _db.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.CustomerId == customerId && c.RestaurantId == restaurantId, ct);
        }

        public IQueryable<CartItem> ItemsByCart(Guid cartId)
        {
            return _db.CartItems.AsNoTracking().Where(i => i.CartId == cartId);
        }

        public IQueryable<Cart> CartsByCustomer(Guid customerId)
        {
            return _db.Carts.AsNoTracking().Where(c => c.CustomerId == customerId);
        }

        public async Task AddCartAsync(Cart cart, CancellationToken ct = default)
        {
            await _db.Carts.AddAsync(cart, ct);
        }

        public async Task AddItemAsync(CartItem item, CancellationToken ct = default)
        {
            await _db.CartItems.AddAsync(item, ct);
        }

        public async Task<CartItem?> GetItemByIdAsync(Guid cartItemId, CancellationToken ct = default)
        {
            return await _db.CartItems
                .Include(i => i.Cart)
                .FirstOrDefaultAsync(i => i.Id == cartItemId, ct);
        }

        public Task RemoveItemAsync(CartItem item, CancellationToken ct = default)
        {
            _db.CartItems.Remove(item);
            return Task.CompletedTask;
        }

        public async Task RemoveItemsByCartAsync(Guid cartId, CancellationToken ct = default)
        {
            var items = _db.CartItems.Where(i => i.CartId == cartId);
            _db.CartItems.RemoveRange(items);
            await Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            await _db.SaveChangesAsync(ct);
        }
    }
}
