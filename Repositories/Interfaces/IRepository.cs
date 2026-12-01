using System.Linq.Expressions;

namespace PharmaDesk.Repositories.Interfaces;

// Basic data access that works for any entity
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    Task<List<T>> FindAsync(Expression<Func<T, bool>> condition);

    // How many rows match (all rows when no condition is given)
    Task<int> CountAsync(Expression<Func<T, bool>>? condition = null);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task SaveAsync();
}
