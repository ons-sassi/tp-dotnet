using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;

namespace tp.Controllers;

public class GenreController : Controller
{
    private readonly ApplicationDbContext _catalogue;

    // le contexte est injecté par le conteneur de services
    public GenreController(ApplicationDbContext catalogue) => _catalogue = catalogue;

    public async Task<IActionResult> Index()
    {
        var genres = await _catalogue.Genres
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync();

        return View(genres);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
            return View(genre);

        _catalogue.Genres.Add(genre);
        await _catalogue.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}
