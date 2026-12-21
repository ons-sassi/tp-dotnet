using tp.Models;
using tp.ViewModels;

namespace tp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(Guid id);
    Task CreateAsync(Genre genre);
    Task<ServiceResult> UpdateAsync(Guid id, string name);
    Task<ServiceResult> DeleteAsync(Guid id);
}
