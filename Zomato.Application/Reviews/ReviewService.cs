using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;
using Zomato.Domain.Enums;

namespace Zomato.Application.Reviews
{
    public sealed class ReviewService : IReviewService
    {
        private readonly IReviewRepository _reviews;
        private readonly IOrderRepository _orders;
        private readonly IRestaurantRepository _restaurants;

        public ReviewService(
            IReviewRepository reviews,
            IOrderRepository orders,
            IRestaurantRepository restaurants)
        {
            _reviews = reviews;
            _orders = orders;
            _restaurants = restaurants;
        }

        public async Task<ReviewResponse> CreateAsync(Guid customerId, CreateReviewRequest request, CancellationToken ct = default)
        {
            // Validate order
            var order = await _orders.GetByIdAsync(request.OrderId, ct)
                        ?? throw new KeyNotFoundException("Order not found.");

            if (order.CustomerId != customerId)
                throw new UnauthorizedAccessException("You can only review your own orders.");

            if (order.Status != OrderStatus.Completed)
                throw new InvalidOperationException("You can review only after the order is completed.");

            // Ensure one review per order/customer
            var exists = await _reviews.ExistsByOrderAndCustomerAsync(request.OrderId, customerId, ct);
            if (exists)
                throw new InvalidOperationException("You have already reviewed this order.");

            if (request.Rating < 1 || request.Rating > 5)
                throw new InvalidOperationException("Rating must be between 1 and 5.");

            var review = new Review
            {
                OrderId = order.Id,
                CustomerId = customerId,
                RestaurantId = order.RestaurantId,
                Rating = request.Rating,
                Comment = request.Comment
            };

            await _reviews.AddAsync(review, ct);
            await _reviews.SaveChangesAsync(ct);

            return Map(review);
        }

        public async Task<ReviewResponse?> GetByOrderForCustomerAsync(Guid customerId, Guid orderId, CancellationToken ct = default)
        {
            var r = await _reviews.GetByOrderAndCustomerAsync(orderId, customerId, ct);
            return r is null ? null : Map(r);
        }

        public Task<PagedReviews> ListForRestaurantAsync(Guid restaurantId, ReviewSearchRequest request, CancellationToken ct = default)
        {
            if (request.PageNumber <= 0) request.PageNumber = 1;
            if (request.PageSize <= 0 || request.PageSize > 100) request.PageSize = 20;

            var q = _reviews.ReviewsByRestaurant(restaurantId);

            if (request.MinRating.HasValue)
                q = q.Where(r => r.Rating >= request.MinRating.Value);
            if (request.MaxRating.HasValue)
                q = q.Where(r => r.Rating <= request.MaxRating.Value);

            q = q.OrderByDescending(r => r.CreatedAt);

            var total = q.Count();
            var items = q.Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize)
                         .Select(Map)
                         .ToList();

            var page = new PagedReviews
            {
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = total,
                Items = items
            };

            return Task.FromResult(page);
        }

        private static ReviewResponse Map(Review r) => new ReviewResponse
        {
            Id = r.Id,
            OrderId = r.OrderId,
            CustomerId = r.CustomerId,
            RestaurantId = r.RestaurantId,
            Rating = r.Rating,
            Comment = r.Comment,
            CreatedAt = r.CreatedAt
        };
    }
}
