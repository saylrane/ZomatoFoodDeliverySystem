using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;
using Zomato.Infrastructure.Persistence;
using Zomato.Application.Restaurants;

namespace Zomato.Infrastructure.Repositories
{
    public class RestaurantRepository : IRestaurantRepository
    {
        private readonly ZomatoDbContext _db;

        public RestaurantRepository(ZomatoDbContext db)
        {
            _db = db;
        }

        public IQueryable<Restaurant> Query()
        {
            // Read-only querying by default
            return _db.Restaurants.AsNoTracking();
        }

        public async Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == id, ct);
        }

        public async Task AddAsync(Restaurant restaurant, CancellationToken ct = default)
        {
            await _db.Restaurants.AddAsync(restaurant, ct);
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            await _db.SaveChangesAsync(ct);
        }

        public async Task<(IReadOnlyList<Restaurant> Items, int TotalCount)> SearchAsync(RestaurantSearchRequest request, CancellationToken ct = default)
        {
            var page = request.PageNumber <= 0 ? 1 : request.PageNumber;
            var size = request.PageSize <= 0 || request.PageSize > 100 ? 20 : request.PageSize;

            var q = _db.Restaurants.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Keyword))
            {
                var kw = request.Keyword.Trim();
                q = q.Where(r =>
                    r.Name.Contains(kw) ||
                    (r.Description != null && r.Description.Contains(kw)) ||
                    (r.CuisineType != null && r.CuisineType.Contains(kw)) ||
                    (r.City != null && r.City.Contains(kw)));
            }

            if (!string.IsNullOrWhiteSpace(request.Cuisine))
            {
                var c = request.Cuisine.Trim();
                q = q.Where(r => r.CuisineType != null && r.CuisineType.Contains(c));
            }

            if (!string.IsNullOrWhiteSpace(request.City))
            {
                var city = request.City.Trim();
                q = q.Where(r => r.City != null && r.City.Contains(city));
            }

            if (request.IsOpen.HasValue)
            {
                q = q.Where(r => r.IsOpen == request.IsOpen.Value);
            }

            if (request.MinRating.HasValue)
            {
                q = q.Where(r => r.AvgRating >= request.MinRating.Value);
            }

            if (request.MinOrderFrom.HasValue)
            {
                q = q.Where(r => r.MinOrderValue == null || r.MinOrderValue >= request.MinOrderFrom.Value);
            }

            if (request.MinOrderTo.HasValue)
            {
                q = q.Where(r => r.MinOrderValue == null || r.MinOrderValue <= request.MinOrderTo.Value);
            }

            // Sorting
            var sortBy = (request.SortBy ?? "name").ToLowerInvariant();
            var sortDir = (request.SortDir ?? "asc").ToLowerInvariant();
            bool desc = sortDir == "desc";

            q = sortBy switch
            {
                "rating" => desc ? q.OrderByDescending(r => r.AvgRating).ThenBy(r => r.Name)
                                 : q.OrderBy(r => r.AvgRating).ThenBy(r => r.Name),
                "minorder" => desc ? q.OrderByDescending(r => r.MinOrderValue).ThenBy(r => r.Name)
                                   : q.OrderBy(r => r.MinOrderValue).ThenBy(r => r.Name),
                "name" or _ => desc ? q.OrderByDescending(r => r.Name)
                                    : q.OrderBy(r => r.Name)
            };

            var total = await q.CountAsync(ct);
            var items = await q.Skip((page - 1) * size).Take(size).ToListAsync(ct);

            return (items, total);
        }
    }
}
