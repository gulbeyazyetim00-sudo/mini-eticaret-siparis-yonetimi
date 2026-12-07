namespace ETicaret.DataAccess.Interfaces;

/// <summary>
/// Tüm repository'lerin ortak işlemleri (ekle, getir, güncelle, sil).
/// Her varlığın kendi arayüzü bunu genişletir: IProductRepository : IRepository&lt;Product&gt;
/// </summary>
public interface IRepository<T> where T : class
{
    IQueryable<T> Query();
    Task<T?> GetByIdAsync(int id);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
