using System;
using tp.Models;
namespace tp.ViewModels;

public class MovieGenreViewModel
{
 public Movie Movie { get; set; }= new Movie();
 public List<Genre> Genres { get; set; }= new List<Genre>();
}
