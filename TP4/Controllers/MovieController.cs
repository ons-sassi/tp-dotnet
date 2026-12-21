using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp.Models;
using tp.Services;
using tp.ViewModels;

namespace tp.Controllers;

// Le contrôleur ne connaît que les services (jamais de DbContext ici)
public class MovieController : Controller
{
    private readonly IMovieService _films;
    private readonly IGenreService _genres;

    public MovieController(IMovieService films, IGenreService genres)
    {
        _films = films;
        _genres = genres;
    }

    // ===================== Consultation (accès libre) =====================

    public async Task<IActionResult> Index(string sortOrder = "id", int page = 1, int pageSize = 5)
    {
        var pageFilms = await _films.GetPagedAsync(sortOrder, page, pageSize);

        var vm = new ViewIndexModel
        {
            Movies = pageFilms.Items,
            Page = pageFilms.Page,
            PageSize = pageFilms.PageSize,
            TotalCount = pageFilms.TotalCount,
            SortOrder = sortOrder
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vm = await _films.GetDetailsAsync(id);
        if (vm is null) return NotFound();

        return View(vm);
    }

    // ===================== Gestion du catalogue (Admin) =====================

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(await PreparerFormulaireAsync(new Movie()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MovieGenreViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.Genres = await _genres.GetAllAsync();
            return View(vm);
        }

        await _films.CreateAsync(vm.Movie);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var film = await _films.GetByIdAsync(id);
        if (film is null) return NotFound();

        return View(await PreparerFormulaireAsync(film));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId", Prefix = "Movie")] Movie saisie)
    {
        if (id != saisie.Id) return NotFound();

        if (!ModelState.IsValid)
            return View(await PreparerFormulaireAsync(saisie));

        var resultat = await _films.UpdateAsync(id, saisie.Name, saisie.GenreId);
        if (resultat.Success)
            return RedirectToAction(nameof(Index));

        ModelState.AddModelError(string.Empty, resultat.Error!);
        return View(await PreparerFormulaireAsync(saisie));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var film = await _films.GetByIdAsync(id);
        if (film is null) return NotFound();

        return View(film);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _films.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    // ===================== Avis (utilisateur connecté) =====================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "NewReview")] MovieReview avis)
    {
        var resultat = await _films.AddReviewAsync(id, avis);

        if (resultat.Success)
            TempData["ReviewSuccess"] = "Merci, votre avis est enregistré.";
        else
            TempData["ReviewError"] = resultat.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<MovieGenreViewModel> PreparerFormulaireAsync(Movie film) => new()
    {
        Movie = film,
        Genres = await _genres.GetAllAsync()
    };
}
