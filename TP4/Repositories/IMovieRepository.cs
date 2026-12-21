using tp.Data;
using tp.Models;

namespace tp.Repositories;

// le générique + deux requêtes propres aux films
public interface IMovieRepository : IGenericRepository<Movie, CatalogueDbContext>
{
    Task<List<Movie>> GetByGenreAsync(Guid genreId);
    Task<List<Movie>> GetAvailableAsync();
}
