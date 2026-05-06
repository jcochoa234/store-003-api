using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Enums;
using Store003Api.IntegrationTests.Infrastructure;

namespace Store003Api.IntegrationTests.Api.Categories;

public class CreateCategoryTests : BaseIntegrationTest
{
    public CreateCategoryTests(IntegrationTestWebAppFactory factory) : base(factory) { }

    [Fact]
    public async Task CreateCategory_ShouldReturn201_WhenValidAndSupervisorRole()
    {
        var client = CreateSupervisorClient();
        var command = new { Name = $"Category-{Guid.NewGuid()}", Description = "Integration test category" };

        var response = await client.PostAsJsonAsync("/api/v1/categories", command);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var categoryId = await response.Content.ReadFromJsonAsync<Guid>();
        categoryId.Should().NotBeEmpty();

        var category = await DbContext.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == categoryId);
        category.Should().NotBeNull();
        category!.Name.Should().Be(command.Name);
        category.Description.Should().Be("Integration test category");
        category.Status.Should().Be(StatusDataPolicy.Active);
    }

    [Fact]
    public async Task CreateCategory_ShouldReturn201_WhenItRole()
    {
        var client = CreateItClient();
        var command = new { Name = $"Category-{Guid.NewGuid()}", Description = "Created by it role" };
        var response = await client.PostAsJsonAsync("/api/v1/categories", command);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateCategory_ShouldReturn401_WhenNotAuthenticated()
    {
        var command = new { Name = "Test", Description = "Test" };
        var response = await Client.PostAsJsonAsync("/api/v1/categories", command);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateCategory_ShouldReturn403_WhenStandardRole()
    {
        var client = CreateStandardClient();
        var command = new { Name = "Test", Description = "Test" };
        var response = await client.PostAsJsonAsync("/api/v1/categories", command);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateCategory_ShouldReturn400_WhenNameIsEmpty()
    {
        var client = CreateSupervisorClient();
        var command = new { Name = "", Description = "No name" };
        var response = await client.PostAsJsonAsync("/api/v1/categories", command);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
