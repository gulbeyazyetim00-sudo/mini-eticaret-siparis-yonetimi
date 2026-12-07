using ETicaret.Data.Context;
using ETicaret.Data.Entities;
using ETicaret.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.DataAccess.Repositories;

public class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(AppDbContext db) : base(db) { }

    public Task<Order?> GetDetailAsync(int id, string? userId = null) =>
        Db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.StatusHistory)
            .Include(o => o.Payment)
            .Include(o => o.Coupon)
            .Include(o => o.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id && (userId == null || o.UserId == userId));

    public Task<List<Order>> GetByUserAsync(string userId) =>
        Db.Orders.Include(o => o.Items).AsNoTracking()
            .Where(o => o.UserId == userId).OrderByDescending(o => o.Tarih).ToListAsync();
}

public class OrderItemRepository : Repository<OrderItem>, IOrderItemRepository
{
    public OrderItemRepository(AppDbContext db) : base(db) { }
}

public class OrderStatusHistoryRepository : Repository<OrderStatusHistory>, IOrderStatusHistoryRepository
{
    public OrderStatusHistoryRepository(AppDbContext db) : base(db) { }
}

public class CartItemRepository : Repository<CartItem>, ICartItemRepository
{
    public CartItemRepository(AppDbContext db) : base(db) { }

    public Task<List<CartItem>> GetByUserAsync(string userId) =>
        Db.CartItems.Include(c => c.Product)
            .Where(c => c.UserId == userId && c.Product!.Aktif)
            .OrderBy(c => c.EklenmeTarihi).AsNoTracking().ToListAsync();

    public Task<CartItem?> FindAsync(string userId, int productId) =>
        Db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

    public Task<int> CountAsync(string userId) =>
        Db.CartItems.Where(c => c.UserId == userId).SumAsync(c => c.Adet);
}

public class FavoriteRepository : Repository<Favorite>, IFavoriteRepository
{
    public FavoriteRepository(AppDbContext db) : base(db) { }

    public Task<List<Favorite>> GetByUserAsync(string userId) =>
        Db.Favorites.Include(f => f.Product).AsNoTracking()
            .Where(f => f.UserId == userId && f.Product!.Aktif)
            .OrderByDescending(f => f.EklenmeTarihi).ToListAsync();

    public Task<Favorite?> FindAsync(string userId, int productId) =>
        Db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);

    public async Task<HashSet<int>> GetProductIdsAsync(string userId) =>
        (await Db.Favorites.Where(f => f.UserId == userId).Select(f => f.ProductId).ToListAsync()).ToHashSet();
}

public class CouponRepository : Repository<Coupon>, ICouponRepository
{
    public CouponRepository(AppDbContext db) : base(db) { }

    public Task<Coupon?> GetByCodeAsync(string kod) =>
        Db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Kod == kod);

    public Task<bool> CodeExistsAsync(string kod, int haricId) =>
        Db.Coupons.AnyAsync(c => c.Kod == kod && c.Id != haricId);
}