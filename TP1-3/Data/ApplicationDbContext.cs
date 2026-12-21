using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using tp.Models;

namespace tp.Data;

// Contexte du catalogue : films et genres
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Genre> Genres { get; set; }
    public DbSet<Movie> Movies { get; set; }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        ConfigurerFilm(mb);
        SeedGenres(mb);
        SeedFilms(mb);
    }

    private static void ConfigurerFilm(ModelBuilder mb)
    {
        // 1 genre -> N films ; on interdit de supprimer un genre qui a encore des films
        mb.Entity<Movie>()
            .HasOne(m => m.Genre)
            .WithMany(g => g.Movies)
            .HasForeignKey(m => m.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        // concurrence optimiste : deux locations simultanées du même film sont détectées
        mb.Entity<Movie>()
            .Property(m => m.IsAvailable)
            .IsConcurrencyToken();
    }

    private static void SeedGenres(ModelBuilder mb)
    {
        // les genres sont lus depuis Data/Seed/genres.json (copié dans bin/ via le .csproj)
        var fichier = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");

        var genres = new List<Genre>();
        if (File.Exists(fichier))
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            genres = JsonSerializer.Deserialize<List<Genre>>(File.ReadAllText(fichier), options) ?? genres;
        }

        mb.Entity<Genre>().HasData(genres);
    }

    private static void SeedFilms(ModelBuilder mb)
    {
        // Ids fixes (mêmes valeurs que dans genres.json)
        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var sf = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        mb.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = sf, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator", GenreId = action, IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = sf, IsAvailable = true });
    }
}
