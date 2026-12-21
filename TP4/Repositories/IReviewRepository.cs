using tp.Models;

namespace tp.Repositories;

// Q3 : n'hérite PAS de IGenericRepository -> MongoDB n'a ni DbContext, ni DbSet, ni IQueryable EF
public interface IReviewRepository
{
    Task<List<MovieReview>> GetByMovieIdAsync(int movieId);
    Task AddAsync(MovieReview review);
    Task<double> GetAverageRatingAsync(int movieId);
}
