using tp.Models;
using tp.ViewModels;

namespace tp.Services;

public interface IRentalService
{
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);       // I.6 (deux contextes)
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);  // 9
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);             // 10
    Task<List<Movie>> GetNeverRentedMoviesAsync();                               // 11
    Task<double> GetAverageRentalsPerCustomerAsync();                            // 12

    Task<ServiceResult> RentAsync(int customerId, int movieId);
    Task<ServiceResult> ReturnAsync(int customerId, int rentalId);

    // Q11 : version vulnérable (sans contrôle de propriétaire), gardée pour la démonstration
    Task<RentalHistoryItemVm?> GetDetailsAsync(int rentalId);
    // Q11 : version corrigée
    Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int customerId, int rentalId);
}
