using ETicaret.Data.Entities;

namespace ETicaret.DataAccess.Interfaces;

public interface IUserRepository
{
    IQueryable<AppUser> Query();
}

public interface IAddressRepository : IRepository<Address>
{
    Task<List<Address>> GetByUserAsync(string userId);
    Task<Address?> GetUserAddressAsync(string userId, int id);
}

public interface IAuditLogRepository : IRepository<AuditLog> { }
