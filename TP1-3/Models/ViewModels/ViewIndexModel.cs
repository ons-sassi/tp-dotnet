namespace tp.Models.ViewModels;

// données de la page liste : les films de la page + infos de tri et pagination
public class ViewIndexModel
{
    public List<Movie> Movies { get; set; } = new();

    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public string SortOrder { get; set; } = "id";

    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    // 1er clic sur une colonne = tri croissant, 2e clic = décroissant
    public string NextSort(string column) =>
        SortOrder == column ? $"{column}_desc" : column;
}
