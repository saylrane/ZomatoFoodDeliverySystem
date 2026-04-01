using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Zomato.Application.Menu
{
    // Category DTOs
    public sealed class CategoryCreateRequest
    {
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    public sealed class CategoryUpdateRequest
    {
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    public sealed class CategoryResponse
    {
        public Guid Id { get; init; }
        public Guid RestaurantId { get; init; }
        public string Name { get; init; } = string.Empty;
        public int SortOrder { get; init; }
        public bool IsActive { get; init; }
        public DateTime CreatedAt { get; init; }
        public IReadOnlyList<ItemResponse> Items { get; init; } = Array.Empty<ItemResponse>();
    }

    // Item DTOs
    public sealed class ItemCreateRequest
    {
        public Guid? CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public bool IsVeg { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; } = true;
    }

    public sealed class ItemUpdateRequest
    {
        public Guid? CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public bool IsVeg { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; } = true;
    }

    public sealed class ItemResponse
    {
        public Guid Id { get; init; }
        public Guid RestaurantId { get; init; }
        public Guid? CategoryId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public decimal Price { get; init; }
        public bool IsVeg { get; init; }
        public string? ImageUrl { get; init; }
        public bool IsAvailable { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    public sealed class MenuResponse
    {
        public Guid RestaurantId { get; init; }
        public IReadOnlyList<CategoryResponse> Categories { get; init; } = Array.Empty<CategoryResponse>();
        public IReadOnlyList<ItemResponse> UncategorisedItems { get; init; } = Array.Empty<ItemResponse>();
    }

    // Service abstraction
    public interface IMenuService
    {
        // Categories (Restaurant owner or Admin)
        Task<CategoryResponse> CreateCategoryAsync(Guid restaurantId, CategoryCreateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
        Task<CategoryResponse> UpdateCategoryAsync(Guid categoryId, CategoryUpdateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
        Task DeleteCategoryAsync(Guid categoryId, Guid callerUserId, bool isAdmin, CancellationToken ct = default);

        // Items (Restaurant owner or Admin)
        Task<ItemResponse> CreateItemAsync(Guid restaurantId, ItemCreateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
        Task<ItemResponse> UpdateItemAsync(Guid itemId, ItemUpdateRequest req, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
        Task DeleteItemAsync(Guid itemId, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
        Task<ItemResponse> ToggleItemAvailabilityAsync(Guid itemId, bool isAvailable, Guid callerUserId, bool isAdmin, CancellationToken ct = default);

        // Public menu (anyone)
        Task<MenuResponse> GetMenuAsync(Guid restaurantId, CancellationToken ct = default);
        Task<ItemResponse?> GetItemAsync(Guid itemId, CancellationToken ct = default);
    }
}

namespace Zomato.Application.Abstractions
{
    using System.Linq;
    using Zomato.Domain.Entities;

    public interface IMenuRepository
    {
        // Categories
        IQueryable<MenuCategory> CategoriesByRestaurant(Guid restaurantId);
        Task<MenuCategory?> GetCategoryByIdAsync(Guid categoryId, CancellationToken ct = default);
        Task AddCategoryAsync(MenuCategory category, CancellationToken ct = default);
        Task RemoveCategoryAsync(MenuCategory category, CancellationToken ct = default);

        // Items
        IQueryable<MenuItem> ItemsByRestaurant(Guid restaurantId);
        Task<MenuItem?> GetItemByIdAsync(Guid itemId, CancellationToken ct = default);
        Task AddItemAsync(MenuItem item, CancellationToken ct = default);
        Task RemoveItemAsync(MenuItem item, CancellationToken ct = default);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
