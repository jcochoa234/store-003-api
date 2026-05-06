using System.Net;
using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.IntegrationTests.Infrastructure;

namespace Store003Api.IntegrationTests.Api.Products;

public class DeleteProductTests : BaseIntegrationTest
{
    public DeleteProductTests(IntegrationTestWebAppFactory factory) : base(factory) { }

    [Fact]
    public async Task DeleteProduct_ShouldReturn204_AndSoftDelete_WhenItRole()
    {
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For delete test");
        var product = Product.Create($"Product-{Guid.NewGuid()}", 99.99m, category.Id);
        DbContext.Categories.Add(category);
        DbContext.Products.Add(product);
        await DbContext.SaveChangesAsync();
        var productId = product.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();
        var response = await client.DeleteAsync($"/api/v1/products/{productId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var deleted = await DbContext.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);
        deleted.Should().NotBeNull();
        deleted!.Status.Should().Be(StatusDataPolicy.Deleted);
    }

    [Fact]
    public async Task DeleteProduct_ShouldReturn404_WhenProductDoesNotExist()
    {
        var client = CreateItClient();
        var response = await client.DeleteAsync($"/api/v1/products/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteProduct_ShouldReturn401_WhenNotAuthenticated()
    {
        var response = await Client.DeleteAsync($"/api/v1/products/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteProduct_ShouldReturn403_WhenSupervisorRole()
    {
        var client = CreateSupervisorClient();
        var response = await client.DeleteAsync($"/api/v1/products/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteProduct_ShouldReturn404_WhenAlreadyDeleted()
    {
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For already-deleted test");
        var product = Product.Create($"Product-{Guid.NewGuid()}", 29.99m, category.Id);
        product.SoftDelete();
        DbContext.Categories.Add(category);
        DbContext.Products.Add(product);
        await DbContext.SaveChangesAsync();
        var productId = product.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();
        var response = await client.DeleteAsync($"/api/v1/products/{productId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
