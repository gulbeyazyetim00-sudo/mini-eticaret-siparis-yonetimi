using Microsoft.EntityFrameworkCore.Storage;

namespace ETicaret.DataAccess.Interfaces;

/// <summary>
/// Unit of Work: tüm repository'leri tek noktada toplar, kaydetme ve transaction'ı yönetir (NFR-11).
/// İş katmanı veritabanına yalnızca bu arayüz üzerinden erişir.
/// </summary>
public interface IUnitOfWork
{
    IProductRepository Products { get; }
    ICategoryRepository Categories { get; }
    IStockMovementRepository StockMovements { get; }
    IReviewRepository Reviews { get; }
    IOrderRepository Orders { get; }
    IOrderItemRepository OrderItems { get; }
    IOrderStatusHistoryRepository OrderStatusHistories { get; }
    ICartItemRepository CartItems { get; }
    IFavoriteRepository Favorites { get; }
    ICouponRepository Coupons { get; }
    IAddressRepository Addresses { get; }
    IAuditLogRepository AuditLogs { get; }
    IUserRepository Users { get; }

    Task<int> SaveAsync();
    Task<IDbContextTransaction> BeginTransactionAsync();
}