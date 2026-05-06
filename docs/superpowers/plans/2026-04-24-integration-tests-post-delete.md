# Integration Tests: POST & DELETE Endpoints Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add integration tests covering POST (create) and DELETE (soft-delete) endpoints for Products and Categories, including full auth coverage (401, 403, and success paths).

**Architecture:** Replace the real Keycloak JWT validation with a lightweight `TestAuthHandler` in the test factory. Tests seed data directly via `DbContext`, call the real API via `HttpClient`, and verify HTTP responses and database state.

**Tech Stack:** xUnit, FluentAssertions, Testcontainers.PostgreSql, WebApplicationFactory, custom `TestAuthHandler`

---

## File Map

| Action | File |
|--------|------|
| Create | `Store003Api.IntegrationTests/Infrastructure/TestAuthHandler.cs` |
| Modify | `Store003Api.IntegrationTests/Infrastructure/IntegrationTestWebAppFactory.cs` |
| Modify | `Store003Api.IntegrationTests/Infrastructure/BaseIntegrationTest.cs` |
| Create | `Store003Api.IntegrationTests/Api/Products/CreateProductTests.cs` |
| Create | `Store003Api.IntegrationTests/Api/Products/DeleteProductTests.cs` |
| Create | `Store003Api.IntegrationTests/Api/Categories/CreateCategoryTests.cs` |
| Create | `Store003Api.IntegrationTests/Api/Categories/DeleteCategoryTests.cs` |

---

### Task 1: Create TestAuthHandler

**Files:**
- Create: `Store003Api.IntegrationTests/Infrastructure/TestAuthHandler.cs`

The real app validates JWTs against Keycloak. In tests there is no Keycloak instance. This handler reads a `X-Test-Roles` header and converts it into `ClaimTypes.Role` claims. If the header is absent the request is treated as unauthenticated (401). The real authorization policies (`It`, `Supervisor`, `Standard`) still evaluate against those claims — no policy logic is bypassed.

- [ ] **Step 1: Create TestAuthHandler.cs**

```csharp
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Store003Api.IntegrationTests.Infrastructure;

/// <summary>
/// Replaces Keycloak JWT validation in tests.
/// Set the "X-Test-Roles" request header to a comma-separated list of roles
/// (e.g. "it" or "supervisor" or "it,supervisor").
/// Omit the header entirely to simulate an unauthenticated request (→ 401).
/// </summary>
public sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string RolesHeader = "X-Test-Roles";

    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RolesHeader, out var roleValues))
            return Task.FromResult(AuthenticateResult.NoResult()); // → 401

        var roles = roleValues.ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "test-user-id"),
            new(ClaimTypes.Name, "test-user"),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
```

- [ ] **Step 2: Verify the file compiles**

```bash
cd Store003Api
dotnet build Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 3: Commit**

```bash
git add Store003Api.IntegrationTests/Infrastructure/TestAuthHandler.cs
git commit -m "test: add TestAuthHandler to bypass Keycloak in integration tests"
```

---

### Task 2: Update IntegrationTestWebAppFactory to use TestAuthHandler

**Files:**
- Modify: `Store003Api.IntegrationTests/Infrastructure/IntegrationTestWebAppFactory.cs`

Replace the real JWT authentication scheme with the `TestAuthHandler` scheme so that all test requests use the header-based auth instead of Keycloak.

- [ ] **Step 1: Replace the full file content**

```csharp
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Store003Api.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Store003Api.IntegrationTests.Infrastructure;

/// <summary>
/// Spins up a real PostgreSQL container via Testcontainers for each test collection.
/// Replaces JWT/Keycloak authentication with TestAuthHandler.
/// </summary>
public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithImage("postgres:15-alpine")
        .WithDatabase("SSTemplateTestDb")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Replace PostgreSQL connection string with Testcontainers instance
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(_dbContainer.GetConnectionString()));

            // Replace Keycloak JWT auth with test handler
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName, _ => { });
        });

        builder.UseEnvironment("Development");
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
    }
}
```

- [ ] **Step 2: Run existing tests — they should still pass**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj --verbosity normal
```

Expected: All 4 tests in `GetProductByIdTests` pass (they test 401 responses, which still work because no `X-Test-Roles` header → `NoResult()` → 401).

- [ ] **Step 3: Commit**

```bash
git add Store003Api.IntegrationTests/Infrastructure/IntegrationTestWebAppFactory.cs
git commit -m "test: replace Keycloak JWT auth with TestAuthHandler in test factory"
```

---

### Task 3: Update BaseIntegrationTest with role helper methods

**Files:**
- Modify: `Store003Api.IntegrationTests/Infrastructure/BaseIntegrationTest.cs`

Store the factory reference and add convenience methods for creating authenticated clients with specific roles.

Role reference (from app authorization policies):
- `"it"` → passes **It** policy (DELETE endpoints) + Supervisor + Standard
- `"supervisor"` → passes **Supervisor** policy (POST, PUT endpoints) + Standard, but NOT It
- `"standard"` → passes Standard only; fails Supervisor and It

- [ ] **Step 1: Replace the full file content**

```csharp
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
```

- [ ] **Step 2: Build to verify no compile errors**

```bash
dotnet build Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 3: Run existing tests again**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj --verbosity normal
```

Expected: All 4 existing tests still pass.

- [ ] **Step 4: Commit**

```bash
git add Store003Api.IntegrationTests/Infrastructure/BaseIntegrationTest.cs
git commit -m "test: add role helper methods to BaseIntegrationTest"
```

---

### Task 4: POST /api/v1/products integration tests

**Files:**
- Create: `Store003Api.IntegrationTests/Api/Products/CreateProductTests.cs`

Tests for `POST /api/v1/products` (`CreateProductCommand`, requires **Supervisor** policy).
Products require a valid `CategoryId` FK — seed a Category via DbContext before each test that needs one.

- [ ] **Step 1: Create the test file**

```csharp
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
```

- [ ] **Step 2: Run the new tests — expect failures (no data conflicts yet)**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj \
  --filter "FullyQualifiedName~CreateProductTests" --verbosity normal
```

Expected: Tests that seed data pass. Auth tests (401, 403) pass immediately. The validation tests (400) depend on the actual validators — if price > 0 is not validated, the test will fail and the validator needs to be checked.

- [ ] **Step 3: If any validation tests fail, check the validator**

Open `Store003Api.Application/Features/Products/Commands/CreateProduct/CreateProductCommandValidator.cs` and verify:
- `Name` must not be empty (`NotEmpty()`)
- `Price` must be greater than 0 (`GreaterThan(0)`)
- `CategoryId` must not be empty (`NotEmpty()`)

If a rule is missing, add it to the validator. Re-run after changes.

- [ ] **Step 4: Run all integration tests**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj --verbosity normal
```

Expected: All tests pass (including the 4 original `GetProductByIdTests`).

- [ ] **Step 5: Commit**

```bash
git add Store003Api.IntegrationTests/Api/Products/CreateProductTests.cs
git commit -m "test: add integration tests for POST /api/v1/products"
```

---

### Task 5: DELETE /api/v1/products/{id} integration tests

**Files:**
- Create: `Store003Api.IntegrationTests/Api/Products/DeleteProductTests.cs`

Tests for `DELETE /api/v1/products/{id}` (`DeleteProductCommand`, requires **It** policy — only `"it"` role).
Soft delete: the product row stays in DB with `Status = Deleted`. Use `IgnoreQueryFilters()` to verify it.

- [ ] **Step 1: Create the test file**

```csharp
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
        // Arrange — seed category + product
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For delete test");
        var product = Product.Create($"Product-{Guid.NewGuid()}", 99.99m, category.Id);
        DbContext.Categories.Add(category);
        DbContext.Products.Add(product);
        await DbContext.SaveChangesAsync();
        var productId = product.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();

        // Act
        var response = await client.DeleteAsync($"/api/v1/products/{productId}");

        // Assert — HTTP
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Assert — product is soft-deleted (still in DB, status = Deleted)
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
        // "supervisor" role passes Supervisor policy but NOT the It policy (DELETE)
        var client = CreateSupervisorClient();

        var response = await client.DeleteAsync($"/api/v1/products/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteProduct_ShouldReturn404_WhenAlreadyDeleted()
    {
        // Arrange — seed and soft-delete a product via DbContext directly
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For already-deleted test");
        var product = Product.Create($"Product-{Guid.NewGuid()}", 29.99m, category.Id);
        product.SoftDelete();
        DbContext.Categories.Add(category);
        DbContext.Products.Add(product);
        await DbContext.SaveChangesAsync();
        var productId = product.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();

        // Act — try to delete a product that is already soft-deleted
        var response = await client.DeleteAsync($"/api/v1/products/{productId}");

        // Assert — global query filter excludes deleted records, so handler sees NotFound
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
```

- [ ] **Step 2: Run the new tests**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj \
  --filter "FullyQualifiedName~DeleteProductTests" --verbosity normal
```

Expected: All pass. If `DeleteProduct_ShouldReturn204` fails with a different status code (e.g. 200), check the `DeleteProductCommandHandler`'s controller action — adjust the expected status code accordingly.

- [ ] **Step 3: Run all integration tests**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj --verbosity normal
```

Expected: All tests pass.

- [ ] **Step 4: Commit**

```bash
git add Store003Api.IntegrationTests/Api/Products/DeleteProductTests.cs
git commit -m "test: add integration tests for DELETE /api/v1/products/{id}"
```

---

### Task 6: POST /api/v1/categories integration tests

**Files:**
- Create: `Store003Api.IntegrationTests/Api/Categories/CreateCategoryTests.cs`

Tests for `POST /api/v1/categories` (`CreateCategoryCommand`, requires **Supervisor** policy).
Categories have no FK dependency — only `Name` and `Description` are needed.

- [ ] **Step 1: Create the directory and test file**

```bash
mkdir -p Store003Api.IntegrationTests/Api/Categories
```

```csharp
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

        // Assert — HTTP
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var categoryId = await response.Content.ReadFromJsonAsync<Guid>();
        categoryId.Should().NotBeEmpty();

        // Assert — DB state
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
```

- [ ] **Step 2: Run the new tests**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj \
  --filter "FullyQualifiedName~CreateCategoryTests" --verbosity normal
```

Expected: All pass.

- [ ] **Step 3: Run all integration tests**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj --verbosity normal
```

Expected: All tests pass.

- [ ] **Step 4: Commit**

```bash
git add Store003Api.IntegrationTests/Api/Categories/CreateCategoryTests.cs
git commit -m "test: add integration tests for POST /api/v1/categories"
```

---

### Task 7: DELETE /api/v1/categories/{id} integration tests

**Files:**
- Create: `Store003Api.IntegrationTests/Api/Categories/DeleteCategoryTests.cs`

Tests for `DELETE /api/v1/categories/{id}` (`DeleteCategoryCommand`, requires **It** policy).
Extra case: a category that has products cannot be hard-deleted at DB level (FK RESTRICT), but soft delete only changes the status row — no FK violation occurs.

- [ ] **Step 1: Create the test file**

```csharp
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
        // Arrange
        var category = Category.Create($"Category-{Guid.NewGuid()}", "For delete test");
        DbContext.Categories.Add(category);
        await DbContext.SaveChangesAsync();
        var categoryId = category.Id;
        DbContext.ChangeTracker.Clear();

        var client = CreateItClient();

        // Act
        var response = await client.DeleteAsync($"/api/v1/categories/{categoryId}");

        // Assert — HTTP
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Assert — category is soft-deleted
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
        // Soft delete only sets status — does NOT remove the row.
        // The FK RESTRICT constraint is not triggered by soft delete.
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

        // Global query filter excludes deleted records → handler sees NotFound
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
```

- [ ] **Step 2: Run the new tests**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj \
  --filter "FullyQualifiedName~DeleteCategoryTests" --verbosity normal
```

Expected: All pass.

- [ ] **Step 3: Run the full integration test suite**

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj --verbosity normal
```

Expected: All tests pass. Final count: 4 (original) + 6 (CreateProduct) + 5 (DeleteProduct) + 5 (CreateCategory) + 6 (DeleteCategory) = **26 tests**.

- [ ] **Step 4: Commit**

```bash
git add Store003Api.IntegrationTests/Api/Categories/DeleteCategoryTests.cs
git commit -m "test: add integration tests for DELETE /api/v1/categories/{id}"
```

---

## Self-Review

**Spec coverage:** This plan covers:
- POST /api/v1/products: success (supervisor, it), 401, 403 (standard), 400 (empty name), 400 (zero price)
- DELETE /api/v1/products/{id}: success + soft-delete verify, 404, 401, 403 (supervisor), 404 (already deleted)
- POST /api/v1/categories: success (supervisor, it), 401, 403 (standard), 400 (empty name)
- DELETE /api/v1/categories/{id}: success, success with products (FK RESTRICT doesn't block soft delete), 404, 401, 403 (supervisor), 404 (already deleted)

**Placeholder scan:** No TBD, no TODO, no vague steps. Every step has exact code and exact commands.

**Type consistency:**
- `StatusDataPolicy` enum used consistently (not `Status`)
- `Category.Create(name, description)` — 2 params ✓
- `Product.Create(name, price, categoryId)` — 3 params ✓
- `DbContext.ChangeTracker.Clear()` called after every seed before API call ✓
- `IgnoreQueryFilters().AsNoTracking()` used in all soft-delete verification ✓
- `TestAuthHandler.RolesHeader` constant used in factory and base class ✓
