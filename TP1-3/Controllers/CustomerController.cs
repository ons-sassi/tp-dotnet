using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;
using tp.Models.ViewModels;

namespace tp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _rentalDb;

    public CustomerController(RentalDbContext rentalDb)
    {
        _rentalDb = rentalDb;
    }

    // Liste des clients avec leur abonnement
    public async Task<IActionResult> Index()
    {
        // Méthode 1 : Include -> on charge l'entité MembershipType complète
        var avecInclude = _rentalDb.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        // Même requête mais suivie par le ChangeTracker (pour comparer)
        var avecSuivi = _rentalDb.Customers
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        // Méthode 2 : Select -> projection, seules les colonnes utiles sont lues
        var avecProjection = _rentalDb.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

        // Affichage du SQL généré dans la console
        AfficherSql("Include + AsNoTracking", avecInclude);
        AfficherSql("Include (avec tracking)", avecSuivi);
        AfficherSql("Select vers ViewModel", avecProjection);

        var clients = await avecInclude.ToListAsync();
        return View(clients);
    }

    [HttpGet]
    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Customer customer)
    {
        if (!ModelState.IsValid)
        {
            LoadMemberships();

            // on récupère tous les messages d'erreur (liaison + validation)
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return View(customer);
        }

        _rentalDb.Customers.Add(customer);
        _rentalDb.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    // remplit la liste déroulante des abonnements
    private void LoadMemberships()
    {
        ViewBag.Memberships = _rentalDb.MembershipTypes
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name })
            .ToList();
    }

    private static void AfficherSql<T>(string titre, IQueryable<T> requete)
    {
        Console.WriteLine($"----- {titre} -----");
        Console.WriteLine(requete.ToQueryString());
        Console.WriteLine();
    }
}
