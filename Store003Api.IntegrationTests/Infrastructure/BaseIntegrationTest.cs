using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Store003Api.Infrastructure.Persistence;

namespace Store003Api.IntegrationTests.Infrastructure;

/// <summary>
/// Base class for all integration tests.
/// Provides an unauthenticated <see cref="Client"/> and a scoped <see cref="DbContext"/>.
/// Use the Create*Client() helpers to get a client authenticated with a specific role.
/// </summary>
public abstract class BaseIntegrationTest : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;
    protected readonly HttpClient Client;
    protected readonly ApplicationDbContext DbContext;
    private readonly IServiceScope _scope;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        _scope = factory.Services.CreateScope();
        DbContext = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Client = factory.CreateClient();
    }

    /// <summary>
    /// Creates an HTTP client authenticated with the given roles.
    /// The TestAuthHandler reads "X-Test-Roles" and sets ClaimTypes.Role accordingly.
    /// </summary>
    protected HttpClient CreateClientWithRoles(params string[] roles)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(",", roles));
        return client;
    }

    /// <summary>
    /// Authenticated as "it" role — passes It (DELETE), Supervisor (POST/PUT), and Standard policies.
    /// </summary>
    protected HttpClient CreateItClient() => CreateClientWithRoles("it");

    /// <summary>
    /// Authenticated as "supervisor" role — passes Supervisor (POST/PUT) and Standard policies.
    /// Does NOT pass the It policy (DELETE endpoints → 403).
    /// </summary>
    protected HttpClient CreateSupervisorClient() => CreateClientWithRoles("supervisor");

    /// <summary>
    /// Authenticated as "standard" role — fails both Supervisor and It policies (→ 403).
    /// Use to verify that non-privileged users cannot create or delete resources.
    /// </summary>
    protected HttpClient CreateStandardClient() => CreateClientWithRoles("standard");
}
