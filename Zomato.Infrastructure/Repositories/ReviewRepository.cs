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
    public class ReviewRepository : IReviewRepository
    {
        private readonly ZomatoDbContext _db;

        public ReviewRepository(ZomatoDbContext db)
        {
            _db = db;
        }

        public IQueryable<Review> ReviewsByRestaurant(Guid restaurantId)
        {
            return _db.Reviews.AsNoTracking().Where(r => r.RestaurantId == restaurantId);
        }

        public async Task<Review?> GetByOrderAndCustomerAsync(Guid orderId, Guid customerId, CancellationToken ct = default)
        {
            return await _db.Reviews
                .FirstOrDefaultAsync(r => r.OrderId == orderId && r.CustomerId == customerId, ct);
        }

        public async Task<bool> ExistsByOrderAndCustomerAsync(Guid orderId, Guid customerId, CancellationToken ct = default)
        {
            return await _db.Reviews
                .AnyAsync(r => r.OrderId == orderId && r.CustomerId == customerId, ct);
        }

        public async Task AddAsync(Review review, CancellationToken ct = default)
        {
            await _db.Reviews.AddAsync(review, ct);
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            await _db.SaveChangesAsync(ct);
        }
    }
}
