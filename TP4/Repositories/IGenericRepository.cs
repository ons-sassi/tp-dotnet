using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace tp.Repositories;

// TContext indique dans quel DbContext chercher l'entité (on en a plusieurs -> Q1)
public interface IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    IQueryable<T> Query();          // requête différée, composée dans les services
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
