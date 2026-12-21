using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp.Models;
using tp.Services;

namespace tp.Controllers;

// toute la gestion des genres est réservée à l'administrateur
[Authorize(Roles = "Admin")]
public class GenreController : Controller
{
    private readonly IGenreService _genres;

    public GenreController(IGenreService genres) => _genres = genres;

    public async Task<IActionResult> Index()
    {
        var liste = await _genres.GetAllAsync();
        return View(liste);
    }

    // ---------- Création ----------

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
            return View(genre);

        await _genres.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    // ---------- Modification ----------

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return NotFound();

        return View(genre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id) return NotFound();
        if (!ModelState.IsValid) return View(genre);

        var resultat = await _genres.UpdateAsync(id, genre.Name);
        return resultat.Success ? RedirectToAction(nameof(Index)) : NotFound();
    }

    // ---------- Suppression ----------

    [HttpGet]
    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return NotFound();

        return View(genre);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        var resultat = await _genres.DeleteAsync(id);

        // ex : le genre contient encore des films
        if (!resultat.Success)
            TempData["GenreError"] = resultat.Error;

        return RedirectToAction(nameof(Index));
    }
}
