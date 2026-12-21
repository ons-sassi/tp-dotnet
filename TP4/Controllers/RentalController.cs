using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using tp.Models;
using tp.Services;
using tp.ViewModels;

namespace tp.Controllers;

// louer / consulter ses locations : il faut être connecté
[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _locations;
    private readonly ICustomerService _clients;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService locations,
                            ICustomerService clients,
                            UserManager<ApplicationUser> userManager)
    {
        _locations = locations;
        _clients = clients;
        _userManager = userManager;
    }

    // POST /Rental/Louer/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int id)
    {
        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur is null)
            return Challenge();

        // si le Customer n'a pas pu être créé à l'inscription, on le crée maintenant
        int? clientId = await _clients.EnsureCustomerAsync(utilisateur);
        if (clientId is null)
        {
            TempData["RentalError"] = "Votre compte client n'est pas prêt, merci de réessayer dans un instant.";
            return RedirectToAction(nameof(MesLocations));
        }

        var resultat = await _locations.RentAsync(clientId.Value, id);
        if (resultat.Success)
            TempData["RentalSuccess"] = "Le film a bien été loué.";
        else
            TempData["RentalError"] = resultat.Error;

        return RedirectToAction(nameof(MesLocations));
    }

    // uniquement les locations de l'utilisateur connecté
    public async Task<IActionResult> MesLocations()
    {
        var clientId = await ClientConnecteAsync();

        // pas encore de Customer = aucune location
        if (clientId is null)
            return View(new List<RentalHistoryItemVm>());

        var historique = await _locations.GetRentalHistoryAsync(clientId.Value);
        return View(historique);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rendre(int id)
    {
        var clientId = await ClientConnecteAsync();
        if (clientId is null)
            return Forbid();

        var resultat = await _locations.ReturnAsync(clientId.Value, id);
        if (resultat.Success)
            TempData["RentalSuccess"] = "Retour enregistré, merci !";
        else
            TempData["RentalError"] = resultat.Error;

        return RedirectToAction(nameof(MesLocations));
    }

    // Q11 : on passe l'id du client au service -> impossible de lire la location d'un autre (IDOR)
    public async Task<IActionResult> Details(int id)
    {
        var clientId = await ClientConnecteAsync();
        if (clientId is null)
            return Forbid();

        var location = await _locations.GetRentalDetailsAsync(clientId.Value, id);
        if (location is null)
            return NotFound();

        return View(location);
    }

    private async Task<int?> ClientConnecteAsync()
    {
        var utilisateur = await _userManager.GetUserAsync(User);
        return utilisateur?.CustomerId;
    }
}
