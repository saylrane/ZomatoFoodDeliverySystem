using FluentValidation;

namespace Zomato.Application.Addresses
{
    public sealed class AddressCreateRequestValidator : AbstractValidator<AddressCreateRequest>
    {
        public AddressCreateRequestValidator()
        {
            RuleFor(x => x.Label).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Line1).NotEmpty().MaximumLength(300);
            RuleFor(x => x.Line2).MaximumLength(300);
            RuleFor(x => x.City).NotEmpty().MaximumLength(100);
            RuleFor(x => x.State).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Zip).NotEmpty().MaximumLength(20);
        }
    }

    public sealed class AddressUpdateRequestValidator : AbstractValidator<AddressUpdateRequest>
    {
        public AddressUpdateRequestValidator()
        {
            RuleFor(x => x.Label).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Line1).NotEmpty().MaximumLength(300);
            RuleFor(x => x.Line2).MaximumLength(300);
            RuleFor(x => x.City).NotEmpty().MaximumLength(100);
            RuleFor(x => x.State).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Zip).NotEmpty().MaximumLength(20);
        }
    }
}
