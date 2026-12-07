using ETicaret.Data.Context;
using ETicaret.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.DataAccess.Repositories;

/// <summary>IRepository&lt;T&gt;'nin EF Core ile ortak uygulaması. Varlık repository'leri bundan türer.</summary>
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly AppDbContext Db;
    public Repository(AppDbContext db) => Db = db;

    public IQueryable<T> Query() => Db.Set<T>();
    public async Task<T?> GetByIdAsync(int id) => await Db.Set<T>().FindAsync(id);
    public async Task AddAsync(T entity) => await Db.Set<T>().AddAsync(entity);
    public void Update(T entity) => Db.Set<T>().Update(entity);
    public void Remove(T entity) => Db.Set<T>().Remove(entity);
}
