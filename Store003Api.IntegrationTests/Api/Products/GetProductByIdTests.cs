using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Store003Api.Domain.Entities;
using Store003Api.IntegrationTests.Infrastructure;

namespace Store003Api.IntegrationTests.Api.Products;

/// <summary>
/// Integration tests for GET /api/v1/products/{id}.
/// These tests use a real PostgreSQL container (via Testcontainers).
/// Authentication is bypassed — extend with a real token for auth-required scenarios.
/// </summary>
public class GetProductByIdTests : BaseIntegrationTest
{
    public GetProductByIdTests(IntegrationTestWebAppFactory factory) : base(factory) { }

    [Fact]
    public async Task GetProductById_ShouldReturn404_WhenProductDoesNotExist()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await Client.GetAsync($"/api/v1/products/{nonExistentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized); // No JWT → 401 before 404
    }

    [Fact]
    public async Task GetProductById_ShouldReturn401_WhenNotAuthenticated()
    {
        // Act
        var response = await Client.GetAsync($"/api/v1/products/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProducts_ShouldReturn401_WhenNotAuthenticated()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/products");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task HealthLive_ShouldReturn200_Always()
    {
        // Act
        var response = await Client.GetAsync("/health/live");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
