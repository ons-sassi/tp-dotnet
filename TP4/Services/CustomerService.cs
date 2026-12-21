using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;
using tp.Repositories;

namespace tp.Services;

// Q8 : stratégie choisie = création "paresseuse" du Customer.
// Appelée à l'inscription ET à la 1re location : si la 1re tentative échoue, la 2e rattrape.
public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer, RentalDbContext> _clients;
    private readonly IGenericRepository<MembershipType, RentalDbContext> _abonnements;
    private readonly IUnitOfWork<RentalDbContext> _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CustomerService> _log;

    public CustomerService(IGenericRepository<Customer, RentalDbContext> clients,
                           IGenericRepository<MembershipType, RentalDbContext> abonnements,
                           IUnitOfWork<RentalDbContext> uow,
                           UserManager<ApplicationUser> userManager,
                           ILogger<CustomerService> log)
    {
        _clients = clients;
        _abonnements = abonnements;
        _uow = uow;
        _userManager = userManager;
        _log = log;
    }

    public async Task<int?> EnsureCustomerAsync(ApplicationUser user)
    {
        try
        {
            // 1) déjà lié à un client existant -> rien à faire
            if (user.CustomerId is int dejaLie &&
                await _clients.Query().AnyAsync(c => c.Id == dejaLie))
            {
                return dejaLie;
            }

            // 2) un client avec cet e-mail existe peut-être déjà
            var email = user.Email!;
            var client = await _clients.Query().FirstOrDefaultAsync(c => c.Email == email);

            // 3) sinon on le crée avec l'abonnement Standard
            if (client is null)
            {
                var standard = await _abonnements.Query().FirstAsync(m => m.Name == "Standard");

                client = new Customer
                {
                    Name = email.Length <= 100 ? email : email.Substring(0, 100),
                    Email = email,
                    MembershipTypeId = standard.Id
                };

                await _clients.AddAsync(client);
                await _uow.SaveChangesAsync();
            }

            // 4) on mémorise le lien côté Identity
            user.CustomerId = client.Id;
            var maj = await _userManager.UpdateAsync(user);
            if (!maj.Succeeded)
            {
                _log.LogWarning("CustomerId non enregistré pour {Email}", email);
                return null;
            }

            return client.Id;
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Échec de création du Customer pour {Email}", user.Email);
            return null;
        }
    }
}
