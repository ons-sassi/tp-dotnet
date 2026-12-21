using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp.Data;
using tp.Models;
using tp.Repositories;
using tp.ViewModels;

namespace tp.Services;

// Toutes les requêtes LINQ "métier" sont ici (syntaxe méthode), pas dans les repositories
public class MovieService : IMovieService
{
    private readonly IMovieRepository _films;
    private readonly IGenericRepository<Genre, CatalogueDbContext> _genres;
    private readonly IReviewRepository _avis;
    private readonly IUnitOfWork<CatalogueDbContext> _uow;
    private readonly ILogger<MovieService> _log;

    public MovieService(IMovieRepository films,
                        IGenericRepository<Genre, CatalogueDbContext> genres,
                        IReviewRepository avis,
                        IUnitOfWork<CatalogueDbContext> uow,
                        ILogger<MovieService> log)
    {
        _films = films;
        _genres = genres;
        _avis = avis;
        _uow = uow;
        _log = log;
    }

    // point de départ commun : films + genre, en lecture seule
    private IQueryable<Movie> FilmsAvecGenre() =>
        _films.Query().AsNoTracking().Include(m => m.Genre);

    // =====================================================================
    //  I.4  Services et LINQ
    // =====================================================================

    // 1. films du genre choisi par l'utilisateur
    public Task<List<Movie>> GetMoviesOfChosenGenreAsync(Guid genreId) =>
        FilmsAvecGenre()
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    // 2. tous les films : nom croissant, puis genre
    public Task<List<Movie>> GetAllOrderedAsync() =>
        FilmsAvecGenre()
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    // 3. films par GenreId (délégué au repository spécifique)
    public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) =>
        _films.GetByGenreAsync(genreId);

    // 4. films disponibles d'un genre, triés et paginés -> tout est traduit en SQL
    public async Task<PagedResult<Movie>> GetAvailableByGenreAsync(
        Guid genreId, string? sortOrder, int page, int pageSize)
    {
        var requete = FilmsAvecGenre()
            .Where(m => m.IsAvailable)
            .Where(m => m.GenreId == genreId);

        requete = sortOrder == "name_desc"
            ? requete.OrderByDescending(m => m.Name)
            : requete.OrderBy(m => m.Name);

        int total = await requete.CountAsync();

        var pagination = requete
            .Skip((page - 1) * pageSize)
            .Take(pageSize);

        // SQL affiché pour le compte rendu : on y voit OFFSET / LIMIT
        _log.LogInformation("Requête n°4 - SQL généré :\n{Sql}", pagination.ToQueryString());

        var films = await pagination.ToListAsync();
        return new PagedResult<Movie>(films, page, pageSize, total);
    }

    // 4 bis. MAUVAISE version volontaire : ToListAsync() trop tôt
    // -> toute la table est chargée en mémoire, puis filtrée/paginée côté C#
    public async Task<List<Movie>> GetAvailableByGenreBadAsync(Guid genreId, int page, int pageSize)
    {
        var tousLesFilms = await _films.Query()
            .Include(m => m.Genre)
            .ToListAsync();                 // <-- exécution immédiate ici

        return tousLesFilms
            .Where(m => m.IsAvailable && m.GenreId == genreId)
            .OrderBy(m => m.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();
    }

    // liste paginée utilisée par la page Index
    public async Task<PagedResult<Movie>> GetPagedAsync(string sortOrder, int page, int pageSize)
    {
        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 50);

        var requete = Trier(FilmsAvecGenre(), sortOrder);

        int total = await requete.CountAsync();
        int nbPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > nbPages) page = nbPages;

        var films = await requete
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Movie>(films, page, pageSize, total);
    }

    private static IQueryable<Movie> Trier(IQueryable<Movie> films, string sortOrder)
    {
        switch (sortOrder)
        {
            case "name":       return films.OrderBy(m => m.Name).ThenBy(m => m.Id);
            case "name_desc":  return films.OrderByDescending(m => m.Name).ThenBy(m => m.Id);
            case "genre":      return films.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id);
            case "genre_desc": return films.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id);
            case "id_desc":    return films.OrderByDescending(m => m.Id);
            default:           return films.OrderBy(m => m.Id);
        }
    }

    // =====================================================================
    //  I.5  Requêtes LINQ avancées (5 à 8)
    // =====================================================================

    // 5. projection : on n'expose pas l'entité Movie
    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _films.Query()
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();

    // 6. nombre de films par genre, genres vides compris
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        // comptage côté SQL : GROUP BY GenreId
        var nbParGenre = await _films.Query()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Nb = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Nb);

        // on part de TOUS les genres pour garder ceux qui n'ont aucun film (0)
        var genres = await _genres.Query()
            .AsNoTracking()
            .Select(g => new { g.Id, g.Name })
            .ToListAsync();

        return genres
            .Select(g => new GenreCountVm(g.Name, nbParGenre.TryGetValue(g.Id, out var nb) ? nb : 0))
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToList();
    }

    // 7. recherche avec filtres optionnels ajoutés au fur et à mesure (IQueryable)
    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var requete = FilmsAvecGenre();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var motCle = keyword.Trim().ToLower();
            requete = requete.Where(m => m.Name.ToLower().Contains(motCle));   // insensible à la casse
        }

        if (genreId is not null)
            requete = requete.Where(m => m.GenreId == genreId);

        if (onlyAvailable)
            requete = requete.Where(m => m.IsAvailable);

        return requete.OrderBy(m => m.Name).ToListAsync();
    }

    // 8. un genre est supprimable s'il ne contient aucun film
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        bool contientDesFilms = await _films.Query().AnyAsync(m => m.GenreId == genreId);
        return !contientDesFilms;
    }

    // =====================================================================
    //  CRUD
    // =====================================================================

    public Task<Movie?> GetByIdAsync(int id) =>
        FilmsAvecGenre().FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;   // jamais saisi par l'utilisateur
        await _films.AddAsync(movie);
        await _uow.SaveChangesAsync();
    }

    public async Task<ServiceResult> UpdateAsync(int id, string name, Guid? genreId)
    {
        var film = await _films.GetByIdAsync(id);   // entité suivie (tracking)
        if (film is null)
            return ServiceResult.Fail("Ce film n'existe pas.");

        film.Name = name;
        film.GenreId = genreId;

        try
        {
            await _uow.SaveChangesAsync();
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("Un autre utilisateur a modifié ce film pendant votre saisie. Rechargez la page puis recommencez.");
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var film = await _films.GetByIdAsync(id);
        if (film is not null)
        {
            _films.Remove(film);
            await _uow.SaveChangesAsync();
        }
        return ServiceResult.Ok();
    }

    // =====================================================================
    //  Détails + avis MongoDB
    // =====================================================================

    public async Task<MovieDetailsViewModel?> GetDetailsAsync(int id)
    {
        var film = await GetByIdAsync(id);
        if (film is null)
            return null;

        var vm = new MovieDetailsViewModel { Movie = film };

        try
        {
            vm.Reviews = await _avis.GetByMovieIdAsync(id);
            vm.AverageRating = await _avis.GetAverageRatingAsync(id);
        }
        catch (MongoException ex)
        {
            // MongoDB arrêté : on affiche quand même la fiche du film
            _log.LogWarning(ex, "Avis indisponibles pour le film {Id}", id);
            vm.ReviewsAvailable = false;
        }

        return vm;
    }

    public async Task<ServiceResult> AddReviewAsync(int movieId, MovieReview review)
    {
        if (review.Rating is < 1 or > 5)
            return ServiceResult.Fail("La note doit être entre 1 et 5.");

        review.MovieId = movieId;

        try
        {
            await _avis.AddAsync(review);
            return ServiceResult.Ok();
        }
        catch (MongoException)
        {
            return ServiceResult.Fail("L'avis n'a pas pu être enregistré : MongoDB ne répond pas.");
        }
    }
}
