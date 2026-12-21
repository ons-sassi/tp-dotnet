using MongoDB.Driver;
using tp.Models;

namespace tp.Services;

public class MongoReviewService
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public MongoReviewService(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MongoDb")
            ?? "mongodb://localhost:27017";
        var databaseName = configuration["MongoDb:DatabaseName"] ?? "TpMovieReviews";
        var client = new MongoClient(connectionString);
        _reviews = client.GetDatabase(databaseName).GetCollection<MovieReview>("reviews");
    }

    public Task<List<MovieReview>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync();

    public Task InsertAsync(MovieReview review) =>
        _reviews.InsertOneAsync(review);

    public async Task<double> GetAverageRatingAsync(int movieId)
    {
        var reviews = await GetByMovieAsync(movieId);
        return reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating);
    }
}
