using ResearchWorksService.Entities;

namespace ResearchWorksService.Repositories;

public interface IResearchWorkRepository
{
    Task<(IReadOnlyList<ResearchWork> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, byte? researchType = null);
    Task<IReadOnlyList<ResearchWork>> SearchAllAsync(string? q, Guid? staffId = null, byte? researchType = null);
    Task<List<ResearchWork>> GetAllAsync(Guid? staffId = null, byte? researchType = null);
    Task<ResearchWork?> GetByIdAsync(Guid id);
    Task<ResearchWork?> GetByStaffTitleYearAsync(Guid staffId, string title, int? year);
    Task<ResearchWork> AddAsync(ResearchWork entity);
    Task UpdateAsync(ResearchWork entity);
    Task<bool> DeleteAsync(Guid id);
}
