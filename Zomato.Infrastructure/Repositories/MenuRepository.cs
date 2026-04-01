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
    public class MenuRepository : IMenuRepository
    {
        private readonly ZomatoDbContext _db;

        public MenuRepository(ZomatoDbContext db)
        {
            _db = db;
        }

        // Categories
        public IQueryable<MenuCategory> CategoriesByRestaurant(Guid restaurantId)
            => _db.MenuCategories.AsNoTracking().Where(c => c.RestaurantId == restaurantId);

        public async Task<MenuCategory?> GetCategoryByIdAsync(Guid categoryId, CancellationToken ct = default)
            => await _db.MenuCategories.FirstOrDefaultAsync(c => c.Id == categoryId, ct);

        public async Task AddCategoryAsync(MenuCategory category, CancellationToken ct = default)
            => await _db.MenuCategories.AddAsync(category, ct);

        public Task RemoveCategoryAsync(MenuCategory category, CancellationToken ct = default)
        {
            _db.MenuCategories.Remove(category);
            return Task.CompletedTask;
        }

        // Items
        public IQueryable<MenuItem> ItemsByRestaurant(Guid restaurantId)
            => _db.MenuItems.AsNoTracking().Where(i => i.RestaurantId == restaurantId);

        public async Task<MenuItem?> GetItemByIdAsync(Guid itemId, CancellationToken ct = default)
            => await _db.MenuItems.FirstOrDefaultAsync(i => i.Id == itemId, ct);

        public async Task AddItemAsync(MenuItem item, CancellationToken ct = default)
            => await _db.MenuItems.AddAsync(item, ct);

        public Task RemoveItemAsync(MenuItem item, CancellationToken ct = default)
        {
            _db.MenuItems.Remove(item);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
            => await _db.SaveChangesAsync(ct);
    }
}
