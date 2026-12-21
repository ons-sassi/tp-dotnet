using Microsoft.EntityFrameworkCore;

namespace tp.Repositories;

// Q2 : un seul endroit qui valide les changements d'un contexte donné.
// Le service fait plusieurs opérations sur les repositories puis appelle SaveChangesAsync une fois.
public interface IUnitOfWork<TContext> where TContext : DbContext
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public class UnitOfWork<TContext> : IUnitOfWork<TContext> where TContext : DbContext
{
    private readonly TContext _context;

    public UnitOfWork(TContext context) => _context = context;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _context.SaveChangesAsync(ct);
}
