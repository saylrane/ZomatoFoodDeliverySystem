using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Zomato.Application.Reviews
{
    public sealed class CreateReviewRequest
    {
        public Guid OrderId { get; set; }
        public int Rating { get; set; } // 1-5
        public string? Comment { get; set; }
    }

    public sealed class ReviewResponse
    {
        public Guid Id { get; init; }
        public Guid OrderId { get; init; }
        public Guid CustomerId { get; init; }
        public Guid RestaurantId { get; init; }
        public int Rating { get; init; }
        public string? Comment { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    public sealed class ReviewSearchRequest
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int? MinRating { get; set; }
        public int? MaxRating { get; set; }
    }

    public sealed class PagedReviews
    {
        public int PageNumber { get; init; }
        public int PageSize { get; init; }
        public int TotalCount { get; init; }
        public IReadOnlyList<ReviewResponse> Items { get; init; } = Array.Empty<ReviewResponse>();
    }

    public interface IReviewService
    {
        Task<ReviewResponse> CreateAsync(Guid customerId, CreateReviewRequest request, CancellationToken ct = default);
        Task<ReviewResponse?> GetByOrderForCustomerAsync(Guid customerId, Guid orderId, CancellationToken ct = default);
        Task<PagedReviews> ListForRestaurantAsync(Guid restaurantId, ReviewSearchRequest request, CancellationToken ct = default);
    }
}

namespace Zomato.Application.Abstractions
{
    using System.Linq;
    using Zomato.Domain.Entities;

    public interface IReviewRepository
    {
        IQueryable<Review> ReviewsByRestaurant(Guid restaurantId);
        Task<Review?> GetByOrderAndCustomerAsync(Guid orderId, Guid customerId, CancellationToken ct = default);
        Task<bool> ExistsByOrderAndCustomerAsync(Guid orderId, Guid customerId, CancellationToken ct = default);
        Task AddAsync(Review review, CancellationToken ct = default);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
