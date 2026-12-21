namespace tp.Models;

public class Genre
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // un genre regroupe plusieurs films (relation 1-N)
    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
