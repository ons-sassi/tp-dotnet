using System.ComponentModel.DataAnnotations;

namespace tp.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le titre doit faire entre {2} et {1} caractères.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Merci de sélectionner un genre.")]
    public Guid? GenreId { get; set; }
    public Genre? Genre { get; set; }

    // passe à false quand le film est loué
    public bool IsAvailable { get; set; } = true;

    // jeton de version (xmin sous PostgreSQL) pour la concurrence optimiste
    public uint Version { get; set; }
}
