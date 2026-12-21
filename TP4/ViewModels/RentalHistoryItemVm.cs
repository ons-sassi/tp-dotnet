
namespace tp.ViewModels;
public record RentalHistoryItemVm(int Id, int MovieId, string Title, DateTime RentedAt, DateTime? ReturnedAt);