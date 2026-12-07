using ETicaret.Data.Context;
using ETicaret.Data.Entities;
using ETicaret.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.DataAccess.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(AppDbContext db) : base(db) { }

    public Task<Product?> GetWithCategoryAsync(int id, bool sadeceAktif) =>
        Db.Products.Include(p => p.Kategori)
            .FirstOrDefaultAsync(p => p.Id == id && (!sadeceAktif || p.Aktif));

    public Task<bool> SkuExistsAsync(string sku, int haricId) =>
        Db.Products.AnyAsync(p => p.SKU == sku && p.Id != haricId);

    public Task<List<Product>> GetCriticalStockAsync() =>
        Db.Products.Where(p => p.Aktif && p.StokMiktari <= p.KritikStok)
            .OrderBy(p => p.StokMiktari).ToListAsync();

    public async Task<bool> TryDecreaseStockAsync(int productId, int adet)
    {
        // UPDATE "Products" SET "StokMiktari" = "StokMiktari" - @adet WHERE "Id" = @id AND "StokMiktari" >= @adet
        var etkilenen = await Db.Products
            .Where(p => p.Id == productId && p.StokMiktari >= adet)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StokMiktari, p => p.StokMiktari - adet));
        return etkilenen == 1;
    }

    public async Task IncreaseStockAsync(int productId, int adet)
    {
        await Db.Products
            .Where(p => p.Id == productId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StokMiktari, p => p.StokMiktari + adet));
    }
}

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(AppDbContext db) : base(db) { }

    public Task<List<Category>> GetAllWithDetailsAsync() =>
        Db.Categories.Include(c => c.UstKategori).Include(c => c.Products)
            .OrderBy(c => c.UstKategoriId == null ? c.Ad : c.UstKategori!.Ad)
                        .ThenBy(c => c.UstKategoriId == null ? 0 : 1).ThenBy(c => c.Ad)
            .ToListAsync();
}

public class StockMovementRepository : Repository<StockMovement>, IStockMovementRepository
{
    public StockMovementRepository(AppDbContext db) : base(db) { }
}

public class ReviewRepository : Repository<Review>, IReviewRepository
{
    public ReviewRepository(AppDbContext db) : base(db) { }

    public Task<List<Review>> GetForProductAsync(int productId) =>
        Db.Reviews.Include(r => r.User).AsNoTracking()
            .Where(r => r.ProductId == productId && r.Onayli)
            .OrderByDescending(r => r.Tarih).ToListAsync();
}
