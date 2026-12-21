using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;
using tp.Repositories;
using tp.ViewModels;

namespace tp.Services;

// Service qui travaille sur les DEUX bases : Rental (location) et Movie (catalogue)
public class RentalService : IRentalService
{
    private readonly IGenericRepository<Rental, RentalDbContext> _locations;
    private readonly IGenericRepository<Customer, RentalDbContext> _clients;
    private readonly IMovieRepository _films;
    private readonly IUnitOfWork<RentalDbContext> _uowLocation;
    private readonly IUnitOfWork<CatalogueDbContext> _uowCatalogue;

    // Q10 (démonstration) : pause entre la lecture du film et son écriture,
    // pour rendre la fenêtre de concurrence observable. 0 = comportement normal.
    private readonly int _delaiDemoSecondes;

    public RentalService(IGenericRepository<Rental, RentalDbContext> locations,
                         IGenericRepository<Customer, RentalDbContext> clients,
                         IMovieRepository films,
                         IUnitOfWork<RentalDbContext> uowLocation,
                         IUnitOfWork<CatalogueDbContext> uowCatalogue,
                         IConfiguration config)
    {
        _locations = locations;
        _clients = clients;
        _films = films;
        _uowLocation = uowLocation;
        _uowCatalogue = uowCatalogue;
        _delaiDemoSecondes = config.GetValue("Demo:RentDelaySeconds", 0);
    }

    // ligne brute lue dans la base location (sans le titre du film)
    private sealed record LigneLocation(int Id, int MovieId, DateTime RentedAt, DateTime? ReturnedAt);

    private IQueryable<LigneLocation> Lignes(IQueryable<Rental> source) =>
        source.Select(r => new LigneLocation(r.Id, r.MovieId, r.RentedAt, r.ReturnedAt));

    // Q4 : pas de JOIN possible entre deux bases.
    // Requête 1 = les locations ; requête 2 = TOUS les titres en une fois (WHERE Id IN (...)).
    // On évite ainsi le N+1 (une requête par location).
    private async Task<List<RentalHistoryItemVm>> AjouterTitresAsync(List<LigneLocation> lignes)
    {
        if (lignes.Count == 0)
            return new List<RentalHistoryItemVm>();

        var idsFilms = lignes.Select(l => l.MovieId).Distinct().ToList();

        var titres = await _films.Query()
            .AsNoTracking()
            .Where(m => idsFilms.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return lignes
            .Select(l => new RentalHistoryItemVm(
                l.Id,
                l.MovieId,
                titres.TryGetValue(l.MovieId, out var titre) ? titre : "(film supprimé)",
                l.RentedAt,
                l.ReturnedAt))
            .ToList();
    }

    // =====================================================================
    //  Requêtes
    // =====================================================================

    // I.6 : historique d'un client (titre du film + date)
    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var lignes = await Lignes(_locations.Query()
                .AsNoTracking()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt))
            .ToListAsync();

        return await AjouterTitresAsync(lignes);
    }

    // 9. les n dernières locations d'un client
    public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
    {
        int combien = Math.Clamp(n, 1, 100);

        var lignes = await Lignes(_locations.Query()
                .AsNoTracking()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .Take(combien))
            .ToListAsync();

        return await AjouterTitresAsync(lignes);
    }

    // 10. films les plus loués : GroupBy dans la base location, titres dans le catalogue
    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var classement = await _locations.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Nb = g.Count() })
            .OrderByDescending(x => x.Nb)
            .ThenBy(x => x.MovieId)
            .Take(Math.Clamp(top, 1, 100))
            .ToListAsync();

        var ids = classement.Select(x => x.MovieId).ToList();
        var titres = await _films.Query()
            .AsNoTracking()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return classement
            .Select(x => new MostRentedMovieVm(
                x.MovieId,
                titres.TryGetValue(x.MovieId, out var titre) ? titre : "(film supprimé)",
                x.Nb))
            .ToList();
    }

    // 11. films jamais loués : ids loués (base location) puis NOT IN (base catalogue)
    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var dejaLoues = await _locations.Query()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        return await _films.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => !dejaLoues.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    // 12. moyenne du nombre de locations par client
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var moyenne = await _clients.Query()
            .Select(c => (double?)c.Rentals.Count())
            .AverageAsync();

        return moyenne ?? 0;   // null si aucun client
    }

    // =====================================================================
    //  Location / retour
    // =====================================================================

    public async Task<ServiceResult> RentAsync(int customerId, int movieId)
    {
        var film = await _films.GetByIdAsync(movieId);
        if (film is null)
            return ServiceResult.Fail("Ce film n'existe pas.");
        if (!film.IsAvailable)
            return ServiceResult.Fail("Désolé, ce film est déjà en location.");

        // Q10 : élargit la fenêtre « lecture -> écriture » (désactivé par défaut)
        if (_delaiDemoSecondes > 0)
            await Task.Delay(TimeSpan.FromSeconds(_delaiDemoSecondes));

        // étape 1 (catalogue) : film indisponible.
        // Q10 : si un autre client a loué le film entre-temps, la version a changé
        // et EF lève DbUpdateConcurrencyException -> on refuse proprement.
        film.IsAvailable = false;
        _films.Update(film);
        try
        {
            await _uowCatalogue.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("Ce film vient d'être loué par quelqu'un d'autre.");
        }

        // étape 2 (location) : création de la ligne Rental
        try
        {
            await _locations.AddAsync(new Rental
            {
                CustomerId = customerId,
                MovieId = movieId,
                RentedAt = DateTime.UtcNow
            });
            await _uowLocation.SaveChangesAsync();
        }
        catch
        {
            // compensation : l'étape 2 a échoué, on annule l'étape 1
            film.IsAvailable = true;
            _films.Update(film);
            await _uowCatalogue.SaveChangesAsync();
            throw;
        }

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ReturnAsync(int customerId, int rentalId)
    {
        // le client ne peut rendre que SES locations
        var location = await _locations.Query()
            .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);

        if (location is null)
            return ServiceResult.Fail("Location introuvable.");
        if (location.ReturnedAt is not null)
            return ServiceResult.Fail("Ce film a déjà été rendu.");

        location.ReturnedAt = DateTime.UtcNow;
        await _uowLocation.SaveChangesAsync();

        var film = await _films.GetByIdAsync(location.MovieId);
        if (film is not null)
        {
            film.IsAvailable = true;
            _films.Update(film);
            await _uowCatalogue.SaveChangesAsync();
        }

        return ServiceResult.Ok();
    }

    // =====================================================================
    //  Q11 : détails d'une location
    // =====================================================================

    // version VULNÉRABLE (IDOR) : n'importe quel id est accepté
    public async Task<RentalHistoryItemVm?> GetDetailsAsync(int rentalId)
    {
        var lignes = await Lignes(_locations.Query()
                .AsNoTracking()
                .Where(r => r.Id == rentalId))
            .ToListAsync();

        return (await AjouterTitresAsync(lignes)).FirstOrDefault();
    }

    // version CORRIGÉE : on vérifie aussi que la location appartient au client connecté
    public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int customerId, int rentalId)
    {
        var lignes = await Lignes(_locations.Query()
                .AsNoTracking()
                .Where(r => r.Id == rentalId && r.CustomerId == customerId))
            .ToListAsync();

        return (await AjouterTitresAsync(lignes)).FirstOrDefault();
    }
}
