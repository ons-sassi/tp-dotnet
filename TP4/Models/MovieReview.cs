using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace tp.Models;

public class MovieReview
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    public int MovieId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public List<string> Tags { get; set; } = new();
    public bool? Spoiler { get; set; }
    public string? Language { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
