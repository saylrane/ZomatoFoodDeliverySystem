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
    public class OrderRepository : IOrderRepository
    {
        private readonly ZomatoDbContext _db;

        public OrderRepository(ZomatoDbContext db)
        {
            _db = db;
        }

        public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return await _db.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id, ct);
        }

        public IQueryable<Order> OrdersByCustomer(Guid customerId)
        {
            return _db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);
        }

        public IQueryable<Order> OrdersByRestaurant(Guid restaurantId)
        {
            return _db.Orders.AsNoTracking().Where(o => o.RestaurantId == restaurantId);
        }

        public async Task AddAsync(Order order, CancellationToken ct = default)
        {
            await _db.Orders.AddAsync(order, ct);
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            await _db.SaveChangesAsync(ct);
        }
    }
}
