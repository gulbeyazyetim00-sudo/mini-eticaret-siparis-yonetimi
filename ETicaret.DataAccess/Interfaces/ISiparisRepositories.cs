using ETicaret.Data.Entities;

namespace ETicaret.DataAccess.Interfaces;

public interface IOrderRepository : IRepository<Order>
{
    /// <summary>Kalemler, durum geçmişi, ödeme, kupon ve müşteriyle birlikte. userId verilirse yalnızca o müşterinin siparişi.</summary>
    Task<Order?> GetDetailAsync(int id, string? userId = null);
    Task<List<Order>> GetByUserAsync(string userId);
}

public interface IOrderItemRepository : IRepository<OrderItem> { }

public interface IOrderStatusHistoryRepository : IRepository<OrderStatusHistory> { }

public interface ICartItemRepository : IRepository<CartItem>
{
    Task<List<CartItem>> GetByUserAsync(string userId);
    Task<CartItem?> FindAsync(string userId, int productId);
    Task<int> CountAsync(string userId);
}

public interface IFavoriteRepository : IRepository<Favorite>
{
    Task<List<Favorite>> GetByUserAsync(string userId);
    Task<Favorite?> FindAsync(string userId, int productId);
    Task<HashSet<int>> GetProductIdsAsync(string userId);
}

public interface ICouponRepository : IRepository<Coupon>
{
    Task<Coupon?> GetByCodeAsync(string kod);
    Task<bool> CodeExistsAsync(string kod, int haricId);
}