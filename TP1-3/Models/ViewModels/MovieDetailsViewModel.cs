using Microsoft.AspNetCore.Mvc.Rendering;

namespace tp.Models.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public List<MovieReview> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public int? CustomerId { get; set; }
    public List<SelectListItem> Customers { get; set; } = new();
    public MovieReview NewReview { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
