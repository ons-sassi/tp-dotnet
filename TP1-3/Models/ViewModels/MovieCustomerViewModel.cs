namespace tp.Models.ViewModels;

// regroupe un film et la liste des clients qui l'ont réservé dans un seul modèle de vue
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
