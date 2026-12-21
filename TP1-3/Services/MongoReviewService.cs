using MongoDB.Driver;
using tp.Models;

namespace tp.Services;

// Accès aux avis stockés dans MongoDB (pas de schéma, pas de migration)
public class MongoReviewService
{
    private const string NomCollection = "reviews";
    private readonly IMongoCollection<MovieReview> _avis;

    public MongoReviewService(IConfiguration config)
    {
        var chaine = config.GetConnectionString("MongoDb") ?? "mongodb://localhost:27017";
        var nomBase = config["MongoDb:DatabaseName"] ?? "TpMovieReviews";

        var client = new MongoClient(chaine);
        _avis = client.GetDatabase(nomBase).GetCollection<MovieReview>(NomCollection);
    }

    // tous les avis d'un film, du plus récent au plus ancien
    public Task<List<MovieReview>> GetByMovieAsync(int movieId) =>
        _avis.Find(a => a.MovieId == movieId)
             .SortByDescending(a => a.CreatedAt)
             .ToListAsync();

    public Task InsertAsync(MovieReview review) => _avis.InsertOneAsync(review);

    // moyenne des notes (0 s'il n'y a encore aucun avis)
    public async Task<double> GetAverageRatingAsync(int movieId)
    {
        var notes = await _avis.Find(a => a.MovieId == movieId)
                               .Project(a => a.Rating)
                               .ToListAsync();

        return notes.Count > 0 ? notes.Average() : 0;
    }
}
