using Microsoft.AspNetCore.Identity;
using tp.Models;

namespace tp.Data;

// Au démarrage : rôles Admin / Customer + compte administrateur.
// Le mot de passe admin vient des User Secrets (ou d'une variable d'environnement),
// jamais du code ni de appsettings.json :
//   dotnet user-secrets set "AdminAccount:Email" "admin@tp.local"
//   dotnet user-secrets set "AdminAccount:Password" "..."
public static class IdentitySeeder
{
    public static readonly string[] Roles = { "Admin", "Customer" };

    public static async Task SeedAsync(IServiceProvider services)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();
        var log = services.GetRequiredService<ILogger<ApplicationUser>>();

        await CreerRolesAsync(roles);

        string? email = config["AdminAccount:Email"];
        string? motDePasse = config["AdminAccount:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse))
        {
            log.LogWarning("Admin non créé : renseignez AdminAccount:Email et AdminAccount:Password dans les User Secrets.");
            return;
        }

        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                City = "N/A"
            };

            var creation = await users.CreateAsync(admin, motDePasse);
            if (!creation.Succeeded)
            {
                var erreurs = string.Join(" | ", creation.Errors.Select(e => e.Description));
                log.LogError("Impossible de créer l'admin : {Erreurs}", erreurs);
                return;
            }
        }

        if (!await users.IsInRoleAsync(admin, "Admin"))
            await users.AddToRoleAsync(admin, "Admin");
    }

    private static async Task CreerRolesAsync(RoleManager<IdentityRole> roles)
    {
        foreach (var nom in Roles)
        {
            if (!await roles.RoleExistsAsync(nom))
                await roles.CreateAsync(new IdentityRole(nom));
        }
    }
}
