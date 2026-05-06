using System.Net;
using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.IntegrationTests.Infrastructure;

namespace Store003Api.IntegrationTests.Api.Categories;

public class DeleteCategoryTests : BaseIntegrationTest
{
    public DeleteCategoryTests(IntegrationTestWebAppFactory factory) : base(factory) { }

    [Fact]
    public async Task DeleteCategory_ShouldReturn204_AndSoftDelete_WhenItRole()
    {
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For delete test");
        DbContext.Categories.Add(category);
        await DbContext.SaveChangesAsync();
        var categoryId = category.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();
        var response = await client.DeleteAsync($"/api/v1/categories/{categoryId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deleted = await DbContext.Categories
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == categoryId);
        deleted.Should().NotBeNull();
        deleted!.Status.Should().Be(StatusDataPolicy.Deleted);
    }

    [Fact]
    public async Task DeleteCategory_ShouldReturn204_WhenCategoryHasProducts()
    {
        var category = Category.Create($"Category-{Guid.NewGuid()}", "Has products");
        var product = Product.Create($"Product-{Guid.NewGuid()}", 19.99m, category.Id);
        DbContext.Categories.Add(category);
        DbContext.Products.Add(product);
        await DbContext.SaveChangesAsync();
        var categoryId = category.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();
        var response = await client.DeleteAsync($"/api/v1/categories/{categoryId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteCategory_ShouldReturn404_WhenCategoryDoesNotExist()
    {
        var client = CreateItClient();
        var response = await client.DeleteAsync($"/api/v1/categories/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteCategory_ShouldReturn401_WhenNotAuthenticated()
    {
        var response = await Client.DeleteAsync($"/api/v1/categories/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteCategory_ShouldReturn403_WhenSupervisorRole()
    {
        var client = CreateSupervisorClient();
        var response = await client.DeleteAsync($"/api/v1/categories/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteCategory_ShouldReturn404_WhenAlreadyDeleted()
    {
        var category = Category.Create($"Category-{Guid.NewGuid()}", "Already deleted");
        category.SoftDelete();
        DbContext.Categories.Add(category);
        await DbContext.SaveChangesAsync();
        var categoryId = category.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();
        var response = await client.DeleteAsync($"/api/v1/categories/{categoryId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
