using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Repositories;

// Generic repository: holds queries only, no business rules
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _set;

    public Repository(ApplicationDbContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    // Tracked, so the caller can change it and save
    public async Task<T?> GetByIdAsync(int id)
    {
        return await _set.FindAsync(id);
    }

    // Read-only lists use AsNoTracking
    public async Task<List<T>> GetAllAsync()
    {
        return await _set.AsNoTracking().ToListAsync();
    }

    public async Task<List<T>> FindAsync(Expression<Func<T, bool>> condition)
    {
        return await _set.AsNoTracking().Where(condition).ToListAsync();
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>>? condition = null)
    {
        return condition == null
            ? await _set.CountAsync()
            : await _set.CountAsync(condition);
    }

    public async Task AddAsync(T entity)
    {
        await _set.AddAsync(entity);
    }

    public void Update(T entity)
    {
        _set.Update(entity);
    }

    public void Remove(T entity)
    {
        _set.Remove(entity);
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }
}
