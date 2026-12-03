using System.ComponentModel.DataAnnotations;

namespace Catalog.Api.Dtos;

public record TagDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

public record CreateTagDto
{
    [Required]
    [StringLength(30)]
    public string Name { get; init; } = string.Empty;
}