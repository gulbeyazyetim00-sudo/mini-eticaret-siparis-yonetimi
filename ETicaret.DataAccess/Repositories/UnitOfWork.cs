using ETicaret.Data.Context;
using ETicaret.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ETicaret.DataAccess.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
        Products = new ProductRepository(db);
        Categories = new CategoryRepository(db);
        StockMovements = new StockMovementRepository(db);
        Reviews = new ReviewRepository(db);
        Orders = new OrderRepository(db);
        OrderItems = new OrderItemRepository(db);
        OrderStatusHistories = new OrderStatusHistoryRepository(db);
        CartItems = new CartItemRepository(db);
        Favorites = new FavoriteRepository(db);
        Coupons = new CouponRepository(db);
        Addresses = new AddressRepository(db);
        AuditLogs = new AuditLogRepository(db);
        Users = new UserRepository(db);
    }

    public IProductRepository Products { get; }
    public ICategoryRepository Categories { get; }
    public IStockMovementRepository StockMovements { get; }
    public IReviewRepository Reviews { get; }
    public IOrderRepository Orders { get; }
    public IOrderItemRepository OrderItems { get; }
    public IOrderStatusHistoryRepository OrderStatusHistories { get; }
    public ICartItemRepository CartItems { get; }
    public IFavoriteRepository Favorites { get; }
    public ICouponRepository Coupons { get; }
    public IAddressRepository Addresses { get; }
    public IAuditLogRepository AuditLogs { get; }
    public IUserRepository Users { get; }

    public Task<int> SaveAsync() => _db.SaveChangesAsync();
    public Task<IDbContextTransaction> BeginTransactionAsync() => _db.Database.BeginTransactionAsync();
}