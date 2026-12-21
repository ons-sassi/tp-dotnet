using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;
using tp.Repositories;
using tp.ViewModels;

namespace tp.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre, CatalogueDbContext> _repo;
    private readonly IUnitOfWork<CatalogueDbContext> _uow;
    private readonly IMovieService _films;

    public GenreService(IGenericRepository<Genre, CatalogueDbContext> repo,
                        IUnitOfWork<CatalogueDbContext> uow,
                        IMovieService films)
    {
        _repo = repo;
        _uow = uow;
        _films = films;
    }

    public Task<List<Genre>> GetAllAsync() =>
        _repo.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetByIdAsync(Guid id) =>
        _repo.Query().AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);

    public async Task CreateAsync(Genre genre)
    {
        await _repo.AddAsync(genre);
        await _uow.SaveChangesAsync();
    }

    public async Task<ServiceResult> UpdateAsync(Guid id, string name)
    {
        var genre = await _repo.GetByIdAsync(id);
        if (genre is null)
            return ServiceResult.Fail("Ce genre n'existe pas.");

        genre.Name = name;
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(Guid id)
    {
        var genre = await _repo.GetByIdAsync(id);
        if (genre is null)
            return ServiceResult.Ok();   // déjà supprimé : rien à faire

        // règle métier (requête n°8) : on ne supprime qu'un genre vide
        if (!await _films.CanDeleteGenreAsync(id))
            return ServiceResult.Fail("Suppression refusée : des films sont encore rattachés à ce genre.");

        _repo.Remove(genre);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
