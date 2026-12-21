using MongoDB.Driver;
using tp.Models;

namespace tp.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<MovieReview> _avis;

    public ReviewRepository(IMongoDatabase db)
    {
        _avis = db.GetCollection<MovieReview>("reviews");
    }

    public Task<List<MovieReview>> GetByMovieIdAsync(int movieId) =>
        _avis.Find(a => a.MovieId == movieId)
             .SortByDescending(a => a.CreatedAt)
             .ToListAsync();

    // pas de SaveChanges : l'insertion est immédiate dans MongoDB
    public Task AddAsync(MovieReview review) => _avis.InsertOneAsync(review);

    public async Task<double> GetAverageRatingAsync(int movieId)
    {
        var notes = await _avis.Find(a => a.MovieId == movieId)
                               .Project(a => a.Rating)
                               .ToListAsync();

        return notes.Count > 0 ? notes.Average() : 0;
    }
}
