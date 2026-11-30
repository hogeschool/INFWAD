using Catalog.Api.Dtos;

namespace Catalog.Api.Services;

public interface ITagService
{
    Task<List<TagDto>> GetAllAsync();
    Task<TagDto?> GetByIdAsync(int id);
    Task<TagDto> CreateAsync(CreateTagDto dto);
    Task<bool> DeleteAsync(int id);
}