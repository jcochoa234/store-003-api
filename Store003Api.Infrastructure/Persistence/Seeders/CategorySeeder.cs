using Store003Api.Domain.Entities;

namespace Store003Api.Infrastructure.Persistence.Seeders;

public static class CategorySeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        if (!context.Categories.Any())
        {
            var electronics = Category.Create("Electronics", "Electronic Devices and Gadgets");
            var clothing = Category.Create("Clothing", "Apparel and Accessories");

            context.Categories.AddRange(electronics, clothing);
            await context.SaveChangesAsync();
        }
    }
}
