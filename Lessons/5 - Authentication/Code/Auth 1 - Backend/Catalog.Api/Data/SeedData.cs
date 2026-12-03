using Catalog.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await SeedCatalogAsync(context);
        await SeedUsersAsync(context);
    }

    private static async Task SeedCatalogAsync(AppDbContext context)
    {
        if (await context.Products.AnyAsync())
        {
            return;
        }

        var computers = new Category { Name = "Computers" };
        var audio = new Category { Name = "Audio" };
        var mobile = new Category { Name = "Mobile" };

        var wireless = new Tag { Name = "Wireless" };
        var sale = new Tag { Name = "Sale" };
        var refurbished = new Tag { Name = "Refurbished" };
        var bestseller = new Tag { Name = "Bestseller" };

        context.Tags.AddRange(wireless, sale, refurbished, bestseller);

        context.Products.AddRange(
            new Product { Title = "Laptop", Price = 1200, Category = computers, Tags = [bestseller] },
            new Product { Title = "Monitor", Price = 300, Category = computers, Tags = [refurbished, sale] },
            new Product { Title = "Headphones", Price = 150, Category = audio, Tags = [wireless, bestseller] },
            new Product { Title = "Speakers", Price = 200, Category = audio, Tags = [wireless] },
            new Product { Title = "Phone", Price = 800, Category = mobile, Tags = [wireless, sale] },
            new Product { Title = "Tablet", Price = 450, Category = mobile }
        );

        await context.SaveChangesAsync();
    }

    private static async Task SeedUsersAsync(AppDbContext context)
    {
        if (await context.Users.AnyAsync())
        {
            return;
        }

        context.Users.AddRange(
            new User
            {
                Username = "gandalf",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("youshallnotpass"),
                Role = "manager"
            },
            new User
            {
                Username = "frodo",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("secondbreakfast")
            }
        );

        await context.SaveChangesAsync();
    }
}