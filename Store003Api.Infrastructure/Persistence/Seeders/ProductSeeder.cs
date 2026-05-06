using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;

namespace Store003Api.Infrastructure.Persistence.Seeders;

public static class ProductSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        if (!context.Products.Any())
        {
            var electronics = await context.Categories.FirstOrDefaultAsync(c => c.Name == "Electronics");
            var clothing = await context.Categories.FirstOrDefaultAsync(c => c.Name == "Clothing");

            if (electronics != null && clothing != null)
            {
                var laptop = Product.Create("Developer Laptop", 1500.00m, electronics.Id);
                var smartphone = Product.Create("Latest Smartphone", 899.99m, electronics.Id);
                var tshirt = Product.Create("Clean Architecture T-Shirt", 25.50m, clothing.Id);

                context.Products.AddRange(laptop, smartphone, tshirt);
                await context.SaveChangesAsync();
            }
        }
    }
}
