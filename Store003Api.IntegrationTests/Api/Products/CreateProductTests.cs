using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.IntegrationTests.Infrastructure;

namespace Store003Api.IntegrationTests.Api.Products;

public class CreateProductTests : BaseIntegrationTest
{
    public CreateProductTests(IntegrationTestWebAppFactory factory) : base(factory) { }

    [Fact]
    public async Task CreateProduct_ShouldReturn201_WhenValidAndSupervisorRole()
    {
        // Arrange — seed a category (FK required by CreateProductCommand)
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For create-product test");
        DbContext.Categories.Add(category);
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();

        var client = CreateSupervisorClient();
        var command = new { Name = $"Product-{Guid.NewGuid()}", Price = 199.99m, CategoryId = category.Id };

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/products", command);

        // Assert — HTTP
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var productId = await response.Content.ReadFromJsonAsync<Guid>();
        productId.Should().NotBeEmpty();

        // Assert — DB state
        var product = await DbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);
        product.Should().NotBeNull();
        product!.Name.Should().Be(command.Name);
        product.Price.Should().Be(199.99m);
        product.CategoryId.Should().Be(category.Id);
        product.Status.Should().Be(StatusDataPolicy.Active);
    }

    [Fact]
    public async Task CreateProduct_ShouldReturn201_WhenItRole()
    {
        // "it" role also passes the Supervisor policy
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For it-role test");
        DbContext.Categories.Add(category);
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();
        var command = new { Name = $"Product-{Guid.NewGuid()}", Price = 49.99m, CategoryId = category.Id };

        var response = await client.PostAsJsonAsync("/api/v1/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateProduct_ShouldReturn401_WhenNotAuthenticated()
    {
        var command = new { Name = "Test", Price = 9.99m, CategoryId = Guid.NewGuid() };

        var response = await Client.PostAsJsonAsync("/api/v1/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateProduct_ShouldReturn403_WhenStandardRole()
    {
        var client = CreateStandardClient();
        var command = new { Name = "Test", Price = 9.99m, CategoryId = Guid.NewGuid() };

        var response = await client.PostAsJsonAsync("/api/v1/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateProduct_ShouldReturn400_WhenNameIsEmpty()
    {
        var client = CreateSupervisorClient();
        var command = new { Name = "", Price = 9.99m, CategoryId = Guid.NewGuid() };

        var response = await client.PostAsJsonAsync("/api/v1/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateProduct_ShouldReturn400_WhenPriceIsZeroOrNegative()
    {
        var client = CreateSupervisorClient();
        var command = new { Name = "Valid Name", Price = 0m, CategoryId = Guid.NewGuid() };

        var response = await client.PostAsJsonAsync("/api/v1/products", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
