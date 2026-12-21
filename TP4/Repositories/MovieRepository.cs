using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;

namespace tp.Repositories;

public class MovieRepository : GenericRepository<Movie, CatalogueDbContext>, IMovieRepository
{
    public MovieRepository(CatalogueDbContext context) : base(context) { }

    // films + leur genre (eager loading)
    private IQueryable<Movie> AvecGenre() =>
        _context.Movies.AsNoTracking().Include(m => m.Genre);

    public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        AvecGenre().Where(m => m.GenreId == genreId).ToListAsync();

    public Task<List<Movie>> GetAvailableAsync() =>
        AvecGenre().Where(m => m.IsAvailable).ToListAsync();
}
