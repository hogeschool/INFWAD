using Catalog.Api.Dtos;
using Catalog.Api.Exceptions;
using Catalog.Api.Models;
using Catalog.Api.Repositories;

namespace Catalog.Api.Services;

public class TagService : ITagService
{
    private readonly IRepository<Tag> _tags;

    public TagService(IRepository<Tag> tags)
    {
        _tags = tags;
    }

    public async Task<List<TagDto>> GetAllAsync()
    {
        var tags = await _tags.GetAllAsync();
        return tags.Select(ToDto).ToList();
    }

    public async Task<TagDto?> GetByIdAsync(int id)
    {
        var tag = await _tags.GetByIdAsync(id);
        return tag is null ? null : ToDto(tag);
    }

    public async Task<TagDto> CreateAsync(CreateTagDto dto)
    {
        var existing = await _tags.FindAsync(t => t.Name == dto.Name);
        if (existing.Count > 0)
        {
            throw new ConflictException($"A tag named '{dto.Name}' already exists");
        }

        var tag = new Tag { Name = dto.Name };
        _tags.Add(tag);
        await _tags.SaveChangesAsync();
        return ToDto(tag);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var tag = await _tags.GetByIdAsync(id);
        if (tag is null) return false;

        _tags.Delete(tag);
        await _tags.SaveChangesAsync();
        return true;
    }

    private static TagDto ToDto(Tag tag) => new()
    {
        Id = tag.Id,
        Name = tag.Name
    };
}