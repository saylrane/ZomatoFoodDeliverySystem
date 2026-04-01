using FluentValidation;

namespace Zomato.Application.Restaurants
{
    public class RestaurantCreateRequestValidator : AbstractValidator<RestaurantCreateRequest>
    {
        public RestaurantCreateRequestValidator()
        {
            RuleFor(x => x.OwnerUserId).NotEmpty();
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).MaximumLength(1000);
            RuleFor(x => x.CuisineType).MaximumLength(100);
            RuleFor(x => x.AddressText).MaximumLength(500);
            RuleFor(x => x.City).MaximumLength(100);
            RuleFor(x => x.Phone).MaximumLength(20);
            RuleFor(x => x.MinOrderValue).GreaterThanOrEqualTo(0).When(x => x.MinOrderValue.HasValue);
            RuleFor(x => x.DeliveryFee).GreaterThanOrEqualTo(0).When(x => x.DeliveryFee.HasValue);
        }
    }

    public class RestaurantUpdateRequestValidator : AbstractValidator<RestaurantUpdateRequest>
    {
        public RestaurantUpdateRequestValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).MaximumLength(1000);
            RuleFor(x => x.CuisineType).MaximumLength(100);
            RuleFor(x => x.AddressText).MaximumLength(500);
            RuleFor(x => x.City).MaximumLength(100);
            RuleFor(x => x.Phone).MaximumLength(20);
            RuleFor(x => x.MinOrderValue).GreaterThanOrEqualTo(0).When(x => x.MinOrderValue.HasValue);
            RuleFor(x => x.DeliveryFee).GreaterThanOrEqualTo(0).When(x => x.DeliveryFee.HasValue);
        }
    }

    public class RestaurantSearchRequestValidator : AbstractValidator<RestaurantSearchRequest>
    {
        public RestaurantSearchRequestValidator()
        {
            RuleFor(x => x.MinRating).InclusiveBetween(0, 5).When(x => x.MinRating.HasValue);
            RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
            RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
            RuleFor(x => x.SortDir).Must(s => string.IsNullOrEmpty(s) || s!.ToLower() is "asc" or "desc")
                .WithMessage("SortDir must be 'asc' or 'desc'.");
        }
    }
}
