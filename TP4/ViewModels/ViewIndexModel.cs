using System;
using tp.Models;

namespace tp.ViewModels;


public class ViewIndexModel
{
  public List<Movie> Movies { get; set; } = new();

    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public string SortOrder { get; set; } = "id";

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    // Clic sur une colonne : si elle est déjà triée en croissant, on passe en décroissant
    public string NextSort(string column)
        => SortOrder == column ? column + "_desc" : column;
}
