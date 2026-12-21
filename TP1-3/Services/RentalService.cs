using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;

namespace tp.Services;

// Location d'un film : touche DEUX bases (catalogue + location), donc pas de transaction commune.
// En cas d'échec de la 2e écriture, on annule la 1re à la main (compensation).
public class RentalService
{
    private readonly ApplicationDbContext _catalogue;
    private readonly RentalDbContext _location;

    public RentalService(ApplicationDbContext catalogue, RentalDbContext location)
    {
        _catalogue = catalogue;
        _location = location;
    }

    public async Task<(bool Success, string? Error)> RentAsync(int movieId, int customerId)
    {
        var film = await _catalogue.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (film is null)
            return (false, "Ce film n'existe pas.");
        if (!film.IsAvailable)
            return (false, "Désolé, ce film est déjà en location.");

        bool clientExiste = await _location.Customers.AnyAsync(c => c.Id == customerId);
        if (!clientExiste)
            return (false, "Veuillez choisir un client valide.");

        // étape 1 : base catalogue -> le film devient indisponible
        film.IsAvailable = false;
        try
        {
            await _catalogue.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // IsAvailable est un jeton de concurrence : quelqu'un l'a loué juste avant nous
            return (false, "Ce film vient d'être loué par quelqu'un d'autre.");
        }

        // étape 2 : base location -> on crée la ligne Rental
        _location.Rentals.Add(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        });

        try
        {
            await _location.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            // compensation : on remet le film disponible
            film.IsAvailable = true;
            await _catalogue.SaveChangesAsync();
            return (false, "Échec de l'enregistrement de la location : " + (ex.InnerException?.Message ?? ex.Message));
        }

        return (true, null);
    }
}
