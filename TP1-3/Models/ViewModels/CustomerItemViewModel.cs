namespace tp.Models.ViewModels;

// Projection légère d'un client : uniquement ce qu'on affiche dans la liste
public class CustomerItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string MembershipName { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
}
