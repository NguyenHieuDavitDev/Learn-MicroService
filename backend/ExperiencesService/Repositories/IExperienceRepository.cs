using ExperiencesService.Entities;

namespace ExperiencesService.Repositories;

public interface IExperienceRepository
{
    Task<(IReadOnlyList<Experience> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, bool? currentOnly = null);
    Task<IReadOnlyList<Experience>> SearchAllAsync(string? q, Guid? staffId = null, bool? currentOnly = null);
    Task<List<Experience>> GetAllAsync(Guid? staffId = null, bool? currentOnly = null);
    Task<Experience?> GetByIdAsync(Guid id);
    Task<Experience?> GetByStaffWorkplaceStartDateAsync(Guid staffId, string workplace, DateOnly startDate);
    Task<Experience> AddAsync(Experience entity);
    Task UpdateAsync(Experience entity);
    Task<bool> DeleteAsync(Guid id);
}
