using Catalog.Api.Dtos;
using Catalog.Api.Exceptions;
using Catalog.Api.Models;
using Catalog.Api.Repositories;

namespace Catalog.Api.Services;

public class ProductService : IProductService
{
    private readonly IRepository<Product> _products;
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Tag> _tags;

    public ProductService(
        IRepository<Product> products,
        IRepository<Category> categories,
        IRepository<Tag> tags)
    {
        _products = products;
        _categories = categories;
        _tags = tags;
    }

    public async Task<List<ProductDto>> GetAllAsync(string? search = null)
    {
        var products = string.IsNullOrWhiteSpace(search)
            ? await _products.GetAllAsync(p => p.Category, p => p.Tags)
            : await _products.FindAsync(
                p => p.Title.ToLower().Contains(search.ToLower()),
                p => p.Category, p => p.Tags);

        return products.Select(ToDto).ToList();
    }

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var product = await _products.GetByIdAsync(id, p => p.Category, p => p.Tags);
        return product is null ? null : ToDto(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto)
    {
        var category = await _categories.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            throw new BadRequestException($"There is no category with id {dto.CategoryId}");
        }

        var tags = await _tags.FindAsync(t => dto.TagIds.Contains(t.Id));
        if (tags.Count != dto.TagIds.Count)
        {
            throw new BadRequestException("One or more tag ids do not exist");
        }

        var product = new Product
        {
            Title = dto.Title,
            Price = dto.Price,
            Category = category,
            Tags = tags
        };

        _products.Add(product);
        await _products.SaveChangesAsync();

        return ToDto(product);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await _products.GetByIdAsync(id, p => p.Tags);
        if (product is null) return null;

        var category = await _categories.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            throw new BadRequestException($"There is no category with id {dto.CategoryId}");
        }

        var tags = await _tags.FindAsync(t => dto.TagIds.Contains(t.Id));
        if (tags.Count != dto.TagIds.Count)
        {
            throw new BadRequestException("One or more tag ids do not exist");
        }

        product.Title = dto.Title;
        product.Price = dto.Price;
        product.Category = category;
        product.Tags = tags;
        await _products.SaveChangesAsync();

        return ToDto(product);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null) return false;

        _products.Delete(product);
        await _products.SaveChangesAsync();

        return true;
    }

    private static ProductDto ToDto(Product product) => new()
    {
        Id = product.Id,
        Title = product.Title,
        Price = product.Price,
        Category = new CategoryDto
        {
            Id = product.Category.Id,
            Name = product.Category.Name
        },
        Tags = product.Tags.Select(t => new TagDto
        {
            Id = t.Id,
            Name = t.Name
        }).ToList()
    };
}