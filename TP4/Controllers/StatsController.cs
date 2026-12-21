using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp.Services;

namespace tp.Controllers;

// Page de démonstration des requêtes LINQ avancées (I.4 n°4 et I.5 n°5 à 12)
[Authorize(Roles = "Admin")]
public class StatsController : Controller
{
    private readonly IMovieService _films;
    private readonly IRentalService _locations;
    private readonly IGenreService _genres;

    public StatsController(IMovieService films, IRentalService locations, IGenreService genres)
    {
        _films = films;
        _locations = locations;
        _genres = genres;
    }

    public async Task<IActionResult> Index(int customerId = 1)
    {
        var genres = await _genres.GetAllAsync();
        var sf = genres.FirstOrDefault(g => g.Name == "Science-fiction")?.Id ?? Guid.Empty;

        ViewBag.Requete4 = await _films.GetAvailableByGenreAsync(sf, "name", 1, 5);
        ViewBag.Requete4Bad = await _films.GetAvailableByGenreBadAsync(sf, 1, 5);
        ViewBag.Liste = await _films.GetMovieListAsync();
        ViewBag.ParGenre = await _films.GetMovieCountByGenreAsync();
        ViewBag.Recherche = await _films.SearchAsync("in", null, false);
        ViewBag.PeutSupprimer = await _films.CanDeleteGenreAsync(sf);
        ViewBag.Dernieres = await _locations.GetLastRentalsAsync(customerId, 3);
        ViewBag.PlusLoues = await _locations.GetMostRentedMoviesAsync(3);
        ViewBag.JamaisLoues = await _locations.GetNeverRentedMoviesAsync();
        ViewBag.Moyenne = await _locations.GetAverageRentalsPerCustomerAsync();

        return View();
    }
}
