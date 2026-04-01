using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Zomato.Application.Addresses
{
    public sealed class AddressCreateRequest
    {
        public string Label { get; set; } = string.Empty;
        public string Line1 { get; set; } = string.Empty;
        public string? Line2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Zip { get; set; } = string.Empty;
    }

    public sealed class AddressUpdateRequest
    {
        public string Label { get; set; } = string.Empty;
        public string Line1 { get; set; } = string.Empty;
        public string? Line2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Zip { get; set; } = string.Empty;
    }

    public sealed class AddressResponse
    {
        public Guid Id { get; init; }
        public Guid CustomerId { get; init; }
        public string Label { get; init; } = string.Empty;
        public string Line1 { get; init; } = string.Empty;
        public string? Line2 { get; init; }
        public string City { get; init; } = string.Empty;
        public string State { get; init; } = string.Empty;
        public string Zip { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }

    public interface IAddressService
    {
        Task<AddressResponse> CreateAsync(Guid customerId, AddressCreateRequest request, CancellationToken ct = default);
        Task<AddressResponse> UpdateAsync(Guid id, Guid customerId, AddressUpdateRequest request, CancellationToken ct = default);
        Task DeleteAsync(Guid id, Guid customerId, CancellationToken ct = default);
        Task<AddressResponse?> GetByIdAsync(Guid id, Guid customerId, CancellationToken ct = default);
        Task<IReadOnlyList<AddressResponse>> ListAsync(Guid customerId, CancellationToken ct = default);
    }
}

namespace Zomato.Application.Abstractions
{
    using System.Linq;
    using Zomato.Domain.Entities;

    public interface IAddressRepository
    {
        IQueryable<Address> QueryByCustomer(Guid customerId);
        Task<Address?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task AddAsync(Address entity, CancellationToken ct = default);
        Task RemoveAsync(Address entity, CancellationToken ct = default);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
