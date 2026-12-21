using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using tp.Models;

namespace tp.Data;

// 3e contexte, dédié à Identity (comptes, rôles) : le catalogue et la location restent indépendants
public class AppIdentityDbContext : IdentityDbContext<ApplicationUser>
{
    public AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // obligatoire : crée les tables AspNet*
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(u =>
        {
            u.Property(x => x.City).HasMaxLength(100);
        });
    }
}
