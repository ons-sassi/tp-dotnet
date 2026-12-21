namespace tp.Models.ViewModels;

// formulaire d'ajout / modification : le film + les genres pour la liste déroulante
public class MovieGenreViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Genre> Genres { get; set; } = new();
}
