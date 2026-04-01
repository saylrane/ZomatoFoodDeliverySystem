using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;

namespace Zomato.Application.Addresses
{
    public sealed class AddressService : IAddressService
    {
        private readonly IAddressRepository _repo;

        public AddressService(IAddressRepository repo)
        {
            _repo = repo;
        }

        public async Task<AddressResponse> CreateAsync(Guid customerId, AddressCreateRequest request, CancellationToken ct = default)
        {
            var entity = new Address
            {
                CustomerId = customerId,
                Label = request.Label,
                Line1 = request.Line1,
                Line2 = request.Line2,
                City = request.City,
                State = request.State,
                Zip = request.Zip
            };

            await _repo.AddAsync(entity, ct);
            await _repo.SaveChangesAsync(ct);

            return Map(entity);
        }

        public async Task<AddressResponse> UpdateAsync(Guid id, Guid customerId, AddressUpdateRequest request, CancellationToken ct = default)
        {
            var entity = await _repo.GetByIdAsync(id, ct);
            if (entity is null || entity.CustomerId != customerId)
                throw new KeyNotFoundException("Address not found");

            entity.Label = request.Label;
            entity.Line1 = request.Line1;
            entity.Line2 = request.Line2;
            entity.City = request.City;
            entity.State = request.State;
            entity.Zip = request.Zip;
            entity.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync(ct);
            return Map(entity);
        }

        public async Task DeleteAsync(Guid id, Guid customerId, CancellationToken ct = default)
        {
            var entity = await _repo.GetByIdAsync(id, ct);
            if (entity is null || entity.CustomerId != customerId)
                throw new KeyNotFoundException("Address not found");

            await _repo.RemoveAsync(entity, ct);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task<AddressResponse?> GetByIdAsync(Guid id, Guid customerId, CancellationToken ct = default)
        {
            var entity = await _repo.GetByIdAsync(id, ct);
            if (entity is null || entity.CustomerId != customerId)
                return null;

            return Map(entity);
        }

        public Task<IReadOnlyList<AddressResponse>> ListAsync(Guid customerId, CancellationToken ct = default)
        {
            var list = _repo.QueryByCustomer(customerId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new AddressResponse
                {
                    Id = a.Id,
                    CustomerId = a.CustomerId,
                    Label = a.Label,
                    Line1 = a.Line1,
                    Line2 = a.Line2,
                    City = a.City,
                    State = a.State,
                    Zip = a.Zip,
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt
                })
                .ToList();

            return Task.FromResult((IReadOnlyList<AddressResponse>)list);
        }

        private static AddressResponse Map(Address a) => new AddressResponse
        {
            Id = a.Id,
            CustomerId = a.CustomerId,
            Label = a.Label,
            Line1 = a.Line1,
            Line2 = a.Line2,
            City = a.City,
            State = a.State,
            Zip = a.Zip,
            CreatedAt = a.CreatedAt,
            UpdatedAt = a.UpdatedAt
        };
    }
}
