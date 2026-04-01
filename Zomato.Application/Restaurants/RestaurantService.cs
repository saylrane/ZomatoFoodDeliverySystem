using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;

namespace Zomato.Application.Restaurants
{
    public class RestaurantService : IRestaurantService
    {
        private readonly IRestaurantRepository _repo;

        public RestaurantService(IRestaurantRepository repo)
        {
            _repo = repo;
        }

        public async Task<RestaurantResponse> CreateAsync(RestaurantCreateRequest request, CancellationToken ct = default)
        {
            var entity = new Restaurant
            {
                OwnerUserId = request.OwnerUserId,
                Name = request.Name,
                Description = request.Description,
                CuisineType = request.CuisineType,
                AddressText = request.AddressText,
                City = request.City,
                Phone = request.Phone,
                IsActive = request.IsActive,
                IsOpen = request.IsOpen,
                OpeningHoursJson = request.OpeningHoursJson,
                MinOrderValue = request.MinOrderValue,
                DeliveryFee = request.DeliveryFee,
                AvgRating = 0m
            };

            await _repo.AddAsync(entity, ct);
            await _repo.SaveChangesAsync(ct);

            return Map(entity);
        }

        public async Task<RestaurantResponse> UpdateAsync(Guid id, RestaurantUpdateRequest request, Guid callerUserId, bool isAdmin, CancellationToken ct = default)
        {
            var entity = await _repo.GetByIdAsync(id, ct);
            if (entity is null)
                throw new KeyNotFoundException("Restaurant not found");

            if (!isAdmin && entity.OwnerUserId != callerUserId)
                throw new UnauthorizedAccessException("You do not own this restaurant");

            entity.Name = request.Name;
            entity.Description = request.Description;
            entity.CuisineType = request.CuisineType;
            entity.AddressText = request.AddressText;
            entity.City = request.City;
            entity.Phone = request.Phone;
            entity.IsActive = request.IsActive;
            entity.IsOpen = request.IsOpen;
            entity.OpeningHoursJson = request.OpeningHoursJson;
            entity.MinOrderValue = request.MinOrderValue;
            entity.DeliveryFee = request.DeliveryFee;
            entity.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync(ct);
            return Map(entity);
        }

        public async Task<RestaurantResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await _repo.GetByIdAsync(id, ct);
            return entity is null ? null : Map(entity);
        }

        public async Task<PagedResult<RestaurantResponse>> SearchAsync(RestaurantSearchRequest request, CancellationToken ct = default)
        {
            // Delegate to repository for efficient EF query composition/pagination
            var (items, total) = await _repo.SearchAsync(request, ct);

            var mapped = items.Select(Map).ToArray();

            return new PagedResult<RestaurantResponse>
            {
                PageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber,
                PageSize = request.PageSize <= 0 ? 20 : request.PageSize,
                TotalCount = total,
                Items = mapped
            };
        }

        private static RestaurantResponse Map(Restaurant r) => new RestaurantResponse
        {
            Id = r.Id,
            OwnerUserId = r.OwnerUserId,
            Name = r.Name,
            Description = r.Description,
            CuisineType = r.CuisineType,
            AddressText = r.AddressText,
            City = r.City,
            Phone = r.Phone,
            IsActive = r.IsActive,
            IsOpen = r.IsOpen,
            OpeningHoursJson = r.OpeningHoursJson,
            MinOrderValue = r.MinOrderValue,
            DeliveryFee = r.DeliveryFee,
            AvgRating = r.AvgRating,
            CreatedAt = r.CreatedAt
        };
    }
}
