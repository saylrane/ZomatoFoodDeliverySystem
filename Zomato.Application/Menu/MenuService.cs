using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;

namespace Zomato.Application.Menu
{
    public sealed class MenuService : IMenuService
    {
        private readonly IMenuRepository _menuRepo;
        private readonly IRestaurantRepository _restaurantRepo;

        public MenuService(IMenuRepository menuRepo, IRestaurantRepository restaurantRepo)
        {
            _menuRepo = menuRepo;
            _restaurantRepo = restaurantRepo;
        }

        // Categories

        public async Task<CategoryResponse> CreateCategoryAsync(Guid restaurantId, CategoryCreateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            await EnsureOwnershipAsync(restaurantId, callerUserId, isAdmin, ct);

            var category = new MenuCategory
            {
                RestaurantId = restaurantId,
                Name = req.Name,
                IsActive = req.IsActive,
                // Domain has SortOrder on entity
                // We map from request
                // If domain didn't have SortOrder, EF config would ignore
                // but our domain has it
                // (see Zomato.Domain.Entities.MenuCategory)
                // So assign:
                // NOTE: Our entity already exposes it; assign below:
            };

            category.SortOrder = req.SortOrder;

            await _menuRepo.AddCategoryAsync(category, ct);
            await _menuRepo.SaveChangesAsync(ct);

            return Map(category, items: Array.Empty<ItemResponse>());
        }

        public async Task<CategoryResponse> UpdateCategoryAsync(Guid categoryId, CategoryUpdateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            var category = await _menuRepo.GetCategoryByIdAsync(categoryId, ct)
                ?? throw new KeyNotFoundException("Category not found");

            await EnsureOwnershipAsync(category.RestaurantId, callerUserId, isAdmin, ct);

            category.Name = req.Name;
            category.IsActive = req.IsActive;
            category.SortOrder = req.SortOrder;
            category.UpdatedAt = DateTime.UtcNow;

            await _menuRepo.SaveChangesAsync(ct);

            // For response Items list, fetch current items under this category
            var items = _menuRepo.ItemsByRestaurant(category.RestaurantId)
                .Where(i => i.CategoryId == category.Id)
                .Select(Map)
                .ToArray();

            return Map(category, items);
        }

        public async Task DeleteCategoryAsync(Guid categoryId, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            var category = await _menuRepo.GetCategoryByIdAsync(categoryId, ct)
                ?? throw new KeyNotFoundException("Category not found");

            await EnsureOwnershipAsync(category.RestaurantId, callerUserId, isAdmin, ct);

            await _menuRepo.RemoveCategoryAsync(category, ct);
            await _menuRepo.SaveChangesAsync(ct);
        }

        // Items

        public async Task<ItemResponse> CreateItemAsync(Guid restaurantId, ItemCreateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            await EnsureOwnershipAsync(restaurantId, callerUserId, isAdmin, ct);

            if (req.CategoryId.HasValue)
            {
                var cat = await _menuRepo.GetCategoryByIdAsync(req.CategoryId.Value, ct);
                if (cat == null || cat.RestaurantId != restaurantId)
                    throw new InvalidOperationException("Invalid category for this restaurant");
            }

            var item = new MenuItem
            {
                RestaurantId = restaurantId,
                CategoryId = req.CategoryId,
                Name = req.Name,
                Description = req.Description,
                Price = req.Price,
                IsAvailable = req.IsAvailable,
                // Domain: IsVeg, ImageUrl are present
                IsVeg = req.IsVeg,
                ImageUrl = req.ImageUrl
            };

            await _menuRepo.AddItemAsync(item, ct);
            await _menuRepo.SaveChangesAsync(ct);

            return Map(item);
        }

        public async Task<ItemResponse> UpdateItemAsync(Guid itemId, ItemUpdateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            var item = await _menuRepo.GetItemByIdAsync(itemId, ct)
                ?? throw new KeyNotFoundException("Item not found");

            await EnsureOwnershipAsync(item.RestaurantId, callerUserId, isAdmin, ct);

            if (req.CategoryId.HasValue)
            {
                var cat = await _menuRepo.GetCategoryByIdAsync(req.CategoryId.Value, ct);
                if (cat == null || cat.RestaurantId != item.RestaurantId)
                    throw new InvalidOperationException("Invalid category for this restaurant");
            }

            item.CategoryId = req.CategoryId;
            item.Name = req.Name;
            item.Description = req.Description;
            item.Price = req.Price;
            item.IsVeg = req.IsVeg;
            item.ImageUrl = req.ImageUrl;
            item.IsAvailable = req.IsAvailable;
            item.UpdatedAt = DateTime.UtcNow;

            await _menuRepo.SaveChangesAsync(ct);
            return Map(item);
        }

        public async Task DeleteItemAsync(Guid itemId, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            var item = await _menuRepo.GetItemByIdAsync(itemId, ct)
                ?? throw new KeyNotFoundException("Item not found");

            await EnsureOwnershipAsync(item.RestaurantId, callerUserId, isAdmin, ct);

            await _menuRepo.RemoveItemAsync(item, ct);
            await _menuRepo.SaveChangesAsync(ct);
        }

        public async Task<ItemResponse> ToggleItemAvailabilityAsync(Guid itemId, bool isAvailable, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            var item = await _menuRepo.GetItemByIdAsync(itemId, ct)
                ?? throw new KeyNotFoundException("Item not found");

            await EnsureOwnershipAsync(item.RestaurantId, callerUserId, isAdmin, ct);

            item.IsAvailable = isAvailable;
            item.UpdatedAt = DateTime.UtcNow;

            await _menuRepo.SaveChangesAsync(ct);
            return Map(item);
        }

        // Public menu

        public async Task<MenuResponse> GetMenuAsync(Guid restaurantId, CancellationToken ct = default)
        {
            // Categories with their active items
            var cats = _menuRepo.CategoriesByRestaurant(restaurantId)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .ToList();

            var items = _menuRepo.ItemsByRestaurant(restaurantId)
                .OrderBy(i => i.Name)
                .ToList();

            var catResponses = cats.Select(c =>
                Map(c, items.Where(i => i.CategoryId == c.Id).Select(Map).ToArray())
            ).ToArray();

            var uncat = items.Where(i => i.CategoryId == null).Select(Map).ToArray();

            return new MenuResponse
            {
                RestaurantId = restaurantId,
                Categories = catResponses,
                UncategorisedItems = uncat
            };
        }

        public async Task<ItemResponse?> GetItemAsync(Guid itemId, CancellationToken ct = default)
        {
            var item = await _menuRepo.GetItemByIdAsync(itemId, ct);
            return item is null ? null : Map(item);
        }

        // Helpers

        private async Task EnsureOwnershipAsync(Guid restaurantId, Guid callerUserId, bool isAdmin, CancellationToken ct)
        {
            if (isAdmin) return;

            var r = await _restaurantRepo.GetByIdAsync(restaurantId, ct)
                ?? throw new KeyNotFoundException("Restaurant not found");

            if (r.OwnerUserId != callerUserId)
                throw new UnauthorizedAccessException("You do not own this restaurant");
        }

        private static CategoryResponse Map(MenuCategory c, IReadOnlyList<ItemResponse> items) => new CategoryResponse
        {
            Id = c.Id,
            RestaurantId = c.RestaurantId,
            Name = c.Name,
            SortOrder = c.SortOrder,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            Items = items
        };

        private static ItemResponse Map(MenuItem i) => new ItemResponse
        {
            Id = i.Id,
            RestaurantId = i.RestaurantId,
            CategoryId = i.CategoryId,
            Name = i.Name,
            Description = i.Description,
            Price = i.Price,
            IsVeg = i.IsVeg,
            ImageUrl = i.ImageUrl,
            IsAvailable = i.IsAvailable,
            CreatedAt = i.CreatedAt
        };
    }
}
