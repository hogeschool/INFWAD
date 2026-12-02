namespace Catalog.Api.Models;

public class Product : IEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public List<Tag> Tags { get; set; } = [];
}