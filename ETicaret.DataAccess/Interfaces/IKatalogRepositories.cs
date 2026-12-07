using ETicaret.Data.Entities;

namespace ETicaret.DataAccess.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetWithCategoryAsync(int id, bool sadeceAktif);
    Task<bool> SkuExistsAsync(string sku, int haricId);
    Task<List<Product>> GetCriticalStockAsync();

    /// <summary>
    /// NFR-12: Stoku atomik olarak düşürür ("WHERE StokMiktari >= adet").
    /// Aynı anda gelen iki istekten yalnızca biri başarılı olur. false = stok yetersiz.
    /// </summary>
    Task<bool> TryDecreaseStockAsync(int productId, int adet);
    Task IncreaseStockAsync(int productId, int adet);
}

public interface ICategoryRepository : IRepository<Category>
{
    /// <summary>Üst kategori ve ürünleriyle birlikte, ağaç sırasına göre</summary>
    Task<List<Category>> GetAllWithDetailsAsync();
}

public interface IStockMovementRepository : IRepository<StockMovement> { }

public interface IReviewRepository : IRepository<Review>
{
    Task<List<Review>> GetForProductAsync(int productId);
}
