using Microsoft.AspNetCore.Identity;

namespace tp.Models;

public class ApplicationUser : IdentityUser
{
    public string City { get; set; } = string.Empty;

    // référence vers le Customer de la base location
    // (pas de vraie clé étrangère : les deux tables sont dans deux bases différentes)
    public int? CustomerId { get; set; }
}
