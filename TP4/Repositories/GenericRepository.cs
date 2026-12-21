using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace tp.Repositories;

// Accès aux données uniquement : pas de SaveChanges ici (c'est le rôle du UnitOfWork)
public class GenericRepository<T, TContext> : IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    protected readonly TContext _context;
    protected readonly DbSet<T> _set;

    public GenericRepository(TContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    public IQueryable<T> Query() => _set;

    public Task<List<T>> GetAllAsync() => _set.AsNoTracking().ToListAsync();

    public async Task<T?> GetByIdAsync(object id) => await _set.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        _set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await _set.AddAsync(entity);

    public void Update(T entity) => _set.Update(entity);

    public void Remove(T entity) => _set.Remove(entity);
}
