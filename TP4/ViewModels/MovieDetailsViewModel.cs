using Microsoft.AspNetCore.Mvc.Rendering;

using tp.Models;

namespace tp.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();
    public List<MovieReview> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public MovieReview NewReview { get; set; } = new();
     public bool ReviewsAvailable { get; set; } = true;
    public string? ErrorMessage { get; set; }
}
