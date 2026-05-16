using Microsoft.EntityFrameworkCore;
using SpareParts.Infrastructure.Data;
using SpareParts.Infrastructure.Data.SpareParts.Infrastructure.Repositories.Interfaces;
using SpareParts.Infrastructure.Repositories.Interfaces;

namespace SpareParts.Infrastructure.Repositories;

public class Repository<T>(AppDbContext db) : IRepository<T> where T : class
{
    protected readonly AppDbContext _db = db;
    protected readonly DbSet<T> _set = db.Set<T>();

    public Task<List<T>> GetAllAsync() => _set.ToListAsync();
    public Task<T?> GetByIdAsync(int id) => _set.FindAsync(id).AsTask();
    public async Task AddAsync(T entity) => await _set.AddAsync(entity);
    public void Update(T entity) => _set.Update(entity);
    public void Remove(T entity) => _set.Remove(entity);
    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}