using tp.Models;

namespace tp.Services;

public interface ICustomerService
{
    // renvoie l'Id du Customer lié à l'utilisateur (le crée si besoin), ou null en cas d'échec
    Task<int?> EnsureCustomerAsync(ApplicationUser user);
}
