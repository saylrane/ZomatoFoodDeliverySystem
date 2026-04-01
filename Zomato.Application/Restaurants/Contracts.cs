using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Zomato.Application.Restaurants
{
    public sealed class RestaurantCreateRequest
    {
        public Guid OwnerUserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? CuisineType { get; set; }
        public string? AddressText { get; set; }
        public string? City { get; set; }
        public string? Phone { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsOpen { get; set; } = true;
        public string? OpeningHoursJson { get; set; }
        public decimal? MinOrderValue { get; set; }
        public decimal? DeliveryFee { get; set; }
    }

    public sealed class RestaurantUpdateRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? CuisineType { get; set; }
        public string? AddressText { get; set; }
        public string? City { get; set; }
        public string? Phone { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsOpen { get; set; } = true;
        public string? OpeningHoursJson { get; set; }
        public decimal? MinOrderValue { get; set; }
        public decimal? DeliveryFee { get; set; }
    }

    public sealed class RestaurantResponse
    {
        public Guid Id { get; init; }
        public Guid OwnerUserId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public string? CuisineType { get; init; }
        public string? AddressText { get; init; }
        public string? City { get; init; }
        public string? Phone { get; init; }
        public bool IsActive { get; init; }
        public bool IsOpen { get; init; }
        public string? OpeningHoursJson { get; init; }
        public decimal? MinOrderValue { get; init; }
        public decimal? DeliveryFee { get; init; }
        public decimal AvgRating { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    public sealed class RestaurantSearchRequest
    {
        public string? Keyword { get; set; } // name/description/cuisine/city
        public string? Cuisine { get; set; }
        public string? City { get; set; }
        public bool? IsOpen { get; set; }
        public decimal? MinRating { get; set; } // 0-5
        public decimal? MinOrderFrom { get; set; }
        public decimal? MinOrderTo { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? SortBy { get; set; } // name, rating, minorder
        public string? SortDir { get; set; } // asc|desc
    }

    public sealed class PagedResult<T>
    {
        public int PageNumber { get; init; }
        public int PageSize { get; init; }
        public int TotalCount { get; init; }
        public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    }

    public interface IRestaurantService
    {
        Task<RestaurantResponse> CreateAsync(RestaurantCreateRequest request, CancellationToken ct = default);
        Task<RestaurantResponse> UpdateAsync(Guid id, RestaurantUpdateRequest request, Guid callerUserId, bool isAdmin, CancellationToken ct = default);
        Task<RestaurantResponse?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<PagedResult<RestaurantResponse>> SearchAsync(RestaurantSearchRequest request, CancellationToken ct = default);
    }
}

namespace Zomato.Application.Abstractions
{
    using Zomato.Domain.Entities;
    using Zomato.Application.Restaurants;
    using System.Linq;

    public interface IRestaurantRepository
    {
        IQueryable<Restaurant> Query(); // for search composition
        Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task AddAsync(Restaurant restaurant, CancellationToken ct = default);
        Task<(IReadOnlyList<Restaurant> Items, int TotalCount)> SearchAsync(RestaurantSearchRequest request, CancellationToken ct = default);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
