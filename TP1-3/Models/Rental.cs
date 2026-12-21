namespace tp.Models;

public class Rental
{
    public int Id { get; set; }

    // le film est dans l'autre base : simple identifiant, pas de propriété de navigation
    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; }
}
