using ETicaret.Data.Context;
using ETicaret.Data.Entities;
using ETicaret.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.DataAccess.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;
    public UserRepository(AppDbContext db) => _db = db;
    public IQueryable<AppUser> Query() => _db.Users;
}

public class AddressRepository : Repository<Address>, IAddressRepository
{
    public AddressRepository(AppDbContext db) : base(db) { }

    public Task<List<Address>> GetByUserAsync(string userId) =>
        Db.Addresses.Where(a => a.UserId == userId).OrderBy(a => a.Id).ToListAsync();

    public Task<Address?> GetUserAddressAsync(string userId, int id) =>
        Db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
}

public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(AppDbContext db) : base(db) { }
}
