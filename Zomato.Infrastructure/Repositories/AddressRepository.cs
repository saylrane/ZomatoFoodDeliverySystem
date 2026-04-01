using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Zomato.Application.Abstractions;
using Zomato.Domain.Entities;
using Zomato.Infrastructure.Persistence;

namespace Zomato.Infrastructure.Repositories
{
    public class AddressRepository : IAddressRepository
    {
        private readonly ZomatoDbContext _db;

        public AddressRepository(ZomatoDbContext db)
        {
            _db = db;
        }

        public IQueryable<Address> QueryByCustomer(Guid customerId)
        {
            return _db.Addresses.AsNoTracking().Where(a => a.CustomerId == customerId);
        }

        public async Task<Address?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return await _db.Addresses.FirstOrDefaultAsync(a => a.Id == id, ct);
        }

        public async Task AddAsync(Address entity, CancellationToken ct = default)
        {
            await _db.Addresses.AddAsync(entity, ct);
        }

        public Task RemoveAsync(Address entity, CancellationToken ct = default)
        {
            _db.Addresses.Remove(entity);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            await _db.SaveChangesAsync(ct);
        }
    }
}
