using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp.Data;
using tp.Models;
using tp.Models.ViewModels;
using tp.Services;

namespace tp.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _catalogue;
    private readonly RentalDbContext _location;
    private readonly RentalService _locationService;
    private readonly MongoReviewService _avisService;

    public MovieController(ApplicationDbContext catalogue,
                           RentalDbContext location,
                           RentalService locationService,
                           MongoReviewService avisService)
    {
        _catalogue = catalogue;
        _location = location;
        _locationService = locationService;
        _avisService = avisService;
    }

    // ===================== LISTE (tri + pagination) =====================

    public async Task<IActionResult> Index(string sortOrder = "id", int page = 1, int pageSize = 5)
    {
        // on ne fait pas confiance aux valeurs reçues dans l'URL
        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> films = _catalogue.Movies
            .AsNoTracking()
            .Include(m => m.Genre);

        films = Trier(films, sortOrder);

        int nbFilms = await films.CountAsync();
        int nbPages = Math.Max(1, (int)Math.Ceiling(nbFilms / (double)pageSize));
        if (page > nbPages) page = nbPages;

        var pageCourante = await films
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var vm = new ViewIndexModel
        {
            Movies = pageCourante,
            Page = page,
            PageSize = pageSize,
            TotalCount = nbFilms,
            SortOrder = sortOrder
        };
        return View(vm);
    }

    // seules ces clés de tri sont acceptées, le reste retombe sur l'Id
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

    // ===================== AJOUT =====================

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(await FormulaireAsync(new Movie()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MovieGenreViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            viewModel.Genres = await ListeGenresAsync();
            return View(viewModel);
        }

        // IsAvailable n'est pas saisi : un nouveau film est toujours disponible
        viewModel.Movie.IsAvailable = true;

        _catalogue.Movies.Add(viewModel.Movie);
        await _catalogue.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // ===================== DÉTAILS + AVIS (SQL Server + MongoDB) =====================

    public async Task<IActionResult> Details(int id)
    {
        var film = await _catalogue.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (film is null)
            return NotFound();

        var vm = new MovieDetailsViewModel { Movie = film };

        // les avis viennent de MongoDB : si la base est arrêtée, on affiche quand même le film
        try
        {
            vm.Reviews = await _avisService.GetByMovieAsync(id);
            vm.AverageRating = await _avisService.GetAverageRatingAsync(id);
        }
        catch (MongoException)
        {
            TempData["MongoError"] = "Les avis sont momentanément indisponibles (MongoDB ne répond pas).";
        }

        vm.Customers = await _location.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var (ok, erreur) = await _locationService.RentAsync(id, customerId);

        if (ok)
            TempData["RentSuccess"] = "Location enregistrée, bon film !";
        else
            TempData["RentError"] = erreur;

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "NewReview")] MovieReview avis)
    {
        if (avis.Rating is < 1 or > 5)
        {
            TempData["ReviewError"] = "La note doit être entre 1 et 5.";
            return RedirectToAction(nameof(Details), new { id });
        }

        avis.MovieId = id;

        try
        {
            await _avisService.InsertAsync(avis);
            TempData["ReviewSuccess"] = "Merci, votre avis est enregistré.";
        }
        catch (MongoException)
        {
            TempData["ReviewError"] = "L'avis n'a pas pu être enregistré : MongoDB ne répond pas.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // ===================== MODIFICATION =====================

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var film = await _catalogue.Movies.FindAsync(id);
        if (film is null)
            return NotFound();

        return View(await FormulaireAsync(film));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId", Prefix = "Movie")] Movie saisie)
    {
        if (id != saisie.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(await FormulaireAsync(saisie));

        var film = await _catalogue.Movies.FindAsync(id);
        if (film is null)
            return NotFound();

        // on ne copie que les champs modifiables ; IsAvailable reste celui de la base
        film.Name = saisie.Name;
        film.GenreId = saisie.GenreId;

        try
        {
            await _catalogue.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty,
                "Un autre utilisateur a modifié ce film pendant votre saisie. Rechargez la page puis recommencez.");
            return View(await FormulaireAsync(saisie));
        }

        return RedirectToAction(nameof(Index));
    }

    // ===================== SUPPRESSION =====================

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var film = await _catalogue.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        return film is null ? NotFound() : View(film);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var film = await _catalogue.Movies.FindAsync(id);

        if (film is not null)
        {
            _catalogue.Movies.Remove(film);
            await _catalogue.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    // ===================== TP1 : routage =====================

    // /Movie/released/2020/03 ou /Movie/released/2020 (month optionnel)
    // route déclarée dans Program.cs (routage conventionnel) avec contraintes
    public IActionResult ByRelease(int year, int? month)
    {
        return month is null
            ? Content($"Films sortis en {year}")
            : Content($"Films sortis le {month:00}/{year}");
    }

    // ===================== TP1 : ViewModel film + clients =====================

    // /Movie/Customers/1 : le film et les clients qui l'ont loué
    public async Task<IActionResult> Customers(int id)
    {
        var film = await _catalogue.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (film is null)
            return NotFound();

        var clients = await _location.Rentals
            .AsNoTracking()
            .Where(r => r.MovieId == id)
            .Select(r => r.Customer!)
            .Distinct()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(new MovieCustomerViewModel { Movie = film, Customers = clients });
    }

    // ===================== TP1 : client par Id (liste statique) =====================

    private static readonly List<Customer> ClientsDemo = new()
    {
        new Customer { Id = 1, Name = "Amal Ben Salah" },
        new Customer { Id = 2, Name = "Youssef Trabelsi" },
        new Customer { Id = 3, Name = "Sarra Gharbi" }
    };

    public IActionResult CustomerDetails(int id)
    {
        var client = ClientsDemo.FirstOrDefault(c => c.Id == id);
        return Content(client?.Name ?? "Client introuvable");
    }

    // ===================== OUTILS =====================

    private Task<List<Genre>> ListeGenresAsync() =>
        _catalogue.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    private async Task<MovieGenreViewModel> FormulaireAsync(Movie film) =>
        new MovieGenreViewModel { Movie = film, Genres = await ListeGenresAsync() };
}
