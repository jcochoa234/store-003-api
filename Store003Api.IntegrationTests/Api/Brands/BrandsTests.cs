using System.Net;
using FluentAssertions;
using Store003Api.IntegrationTests.Infrastructure;

namespace Store003Api.IntegrationTests.Api.Brands;

public class BrandsTests : BaseIntegrationTest
{
    public BrandsTests(IntegrationTestWebAppFactory factory) : base(factory) { }

    [Fact]
    public async Task GetBrands_ShouldReturn401_WhenNotAuthenticated()
    {
        var response = await Client.GetAsync("/api/v1/brands");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetBrandById_ShouldReturn401_WhenNotAuthenticated()
    {
        var response = await Client.GetAsync($"/api/v1/brands/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateBrand_ShouldReturn401_WhenNotAuthenticated()
    {
        var content = new System.Net.Http.StringContent(
            "{\"name\":\"Nike\",\"slug\":\"nike\"}",
            System.Text.Encoding.UTF8,
            "application/json");
        var response = await Client.PostAsync("/api/v1/brands", content);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task HealthLive_ShouldReturn200_Always()
    {
        var response = await Client.GetAsync("/health/live");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
