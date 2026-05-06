# Project Rules & Guidelines

To maintain the integrity of Clean Architecture and DDD, all team members must adhere to the following rules when contributing to **Store003Api**.

---

## 1. Clean Architecture — Dependency Direction

The **Dependency Rule** strictly points inwards:

```
Api → Infrastructure → Application → Domain
```

* `Domain` — knows nothing about any other layer. Zero external dependencies.
* `Application` — depends only on `Domain`. Contains use cases, abstractions, and behaviors.
* `Infrastructure` — implements abstractions defined in `Application` and `Domain`.
* `Api` — ties everything together but must not contain business logic.

**Never do this:**
* Reference `Store003Api.Infrastructure` from `Domain` or `Application`.
* Put EF Core attributes (`[Table]`, `[Column]`) inside Domain entities.
* Call `DbContext` or repositories directly from controllers.

---

## 2. Entities, `AggregateRoot`, and `ValueObject`

### Entity vs AggregateRoot

| Base class | Use when |
|---|---|
| `Entity` | The type maps to a table but **never raises domain events** (e.g., `AuditEntry`) |
| `AggregateRoot` | The type is the root of a consistency boundary and **can raise domain events** |

`Entity` provides: `Id` (Guid), `Status` (StatusDataPolicy), `CreatedAt`, `UpdatedAt`, `SoftDelete()`.
`AggregateRoot` extends `Entity` with: `RaiseDomainEvent()`, `GetDomainEvents()`, `ClearDomainEvents()`.

**Rules:**
* Use factory methods (`Entity.Create(...)`) for entity creation — never `new` from outside the domain.
* Keep setters `private`. Expose state changes through explicit methods (`Update(...)`, `SoftDelete()`).
* Raise domain events **only from inside entity methods**, never from handlers or controllers.
* Only `AggregateRoot` subclasses can raise domain events. `UnitOfWork` only collects events from `Entries<AggregateRoot>()`.

### ValueObject

Use `ValueObject` (not `Entity`) for **immutable types with no identity** — for example: `Money`, `Email`, `Address`.

```csharp
public sealed class Money : ValueObject
{
    public decimal Amount { get; }
    public string Currency { get; }
    public Money(decimal amount, string currency) { Amount = amount; Currency = currency; }
    protected override IEnumerable<object?> GetEqualityComponents() { yield return Amount; yield return Currency; }
}
```

**Rules:**
* Value objects must be immutable — no setters, no `Id`.
* Equality is defined by their components, not by reference.
* Place value objects in `Domain/ValueObjects/` or inline within the owning aggregate's folder.

---

## 3. Fluent API Configuration

All EF Core mapping configurations must reside in `Store003Api.Infrastructure/Persistence/Configurations/`. Create one `IEntityTypeConfiguration<T>` class per entity.

**Rules:**
* All table names and column names must use `snake_case`.
* Add `HasQueryFilter(e => e.Status != StatusDataPolicy.Deleted)` for every entity that supports soft delete.
* Never use Data Annotations (`[Required]`, `[MaxLength]`) in Domain entities — use Fluent API only.

---

## 4. Data Seeding

Do **not** use `builder.HasData()` in Fluent API configurations — it clutters migration files and is environment-agnostic.

If a new entity requires default records:
1. Create a dedicated seeder class in `Infrastructure/Persistence/Seeders/` (e.g., `CustomerSeeder.cs`).
2. Add it to `ApplicationDbContextSeed.SeedSampleDataAsync()`.
3. Always guard with an existence check (`if (!context.Entities.Any())`) to keep seeding idempotent.

---

## 5. CQRS & Vertical Slices

The Application layer is organized by **Features** (Vertical Slice Architecture). Every entity feature must have its own isolated folder:

```
Features/
└── [Entity]/
    ├── Commands/
    │   └── Create[Entity]/
    │       ├── Create[Entity]Command.cs           ← record : IRequest<Result<Guid>>
    │       ├── Create[Entity]CommandHandler.cs    ← IRequestHandler<,>
    │       └── Create[Entity]CommandValidator.cs  ← AbstractValidator<>
    ├── Queries/
    │   └── Get[Entity]ById/
    │       ├── Get[Entity]ByIdQuery.cs            ← record : IRequest<Result<Dto>>
    │       └── Get[Entity]ByIdQueryHandler.cs
    └── DTOs/
        ├── [Entity]Dto.cs
        └── [Entity]Mappings.cs                   ← static ToDto() extension
```

**Rules:**
* Commands return `Result<Guid>` (create) or `Result<Unit>` (update/delete).
* Queries return `Result<PagedResponse<Dto>>` or `Result<Dto>`.
* **Always add a validator** for every Command. Add one for Queries that accept `page`/`pageSize` parameters (enforce `page >= 1`, `pageSize 1–100`).
* Never call repositories directly from controllers — always dispatch via `IMediator.Send(...)`.
* Never throw exceptions for expected business failures — return `Result.Failure(error)`.

---

## 6. Pipeline Behaviors

Every request automatically passes through two pipeline behaviors (in this order):

1. **`LoggingBehavior`** — logs the request name, user, and execution time. Always the outermost layer.
2. **`ValidationBehavior`** — runs all `IValidator<TRequest>` in parallel before the handler.

To add a new cross-cutting concern (e.g., caching, performance monitoring):
1. Create a new class implementing `IPipelineBehavior<TRequest, TResponse>` in `Application/Behaviors/`.
2. Register it in `Application/DependencyInjection.cs` **before** `ValidationBehavior` if it should wrap validation, or after if it should run closer to the handler.

---

## 7. Domain Events

When something meaningful happens in the domain, raise a typed event inside the entity method:

```csharp
// 1. Define the event in the same feature folder
public record ProductCreatedDomainEvent(Guid ProductId) : IDomainEvent;

// 2. Raise it inside the entity
public static Product Create(string name, decimal price, Guid categoryId)
{
    var product = new Product(Guid.NewGuid(), name, price, categoryId);
    product.RaiseDomainEvent(new ProductCreatedDomainEvent(product.Id));
    return product;
}

// 3. Handle it in Application/Features/[Entity]/Events/
public class ProductCreatedDomainEventHandler : IDomainEventHandler<ProductCreatedDomainEvent>
{
    public Task Handle(ProductCreatedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        // e.g., send notification, update read model, publish integration event
        return Task.CompletedTask;
    }
}
```

`UnitOfWork` dispatches all raised events **after** `SaveChangesAsync` completes. Register handlers in `Infrastructure/DependencyInjection.cs`.

---

## 8. Result Pattern

All handlers must return `Result<T>`. Controllers use `result.Match(onSuccess, onFailure)`.

```csharp
// Handler
return Result.Failure<Guid>(Error.NotFound("Product.NotFound", "Product not found."));
return Result.Success(product.Id);

// Controller
var result = await Mediator.Send(command);
return result.Match(
    id => CreatedAtAction(nameof(GetById), new { id }, id),
    HandleFailure);
```

`HandleFailure` in `ApiController` maps `ErrorType` to HTTP status codes:
* `ErrorType.NotFound` → 404
* `ErrorType.Conflict` → 409
* anything else → 400

---

## 9. Generic Repository

Use `IRepository<T>` for standard CRUD. Only create a specialized repository interface (e.g., `IProductRepository`) when you need complex queries not covered by the generic base.

* Interfaces live in `Domain/Repositories/`.
* Implementations live in `Infrastructure/Persistence/Repositories/`.
* Always use `IUnitOfWork.SaveChangesAsync()` — never `context.SaveChangesAsync()` directly from handlers.
* All read methods (`GetByIdAsync`, `GetAllAsync`, `GetPagedAsync`) use `.AsNoTracking()`. Never call `.Update()` on an entity retrieved via these methods — load tracked if you need to modify it via `DbContext.Set<T>().FindAsync(id)`.

---

## 10. Configuration

* Use the Options pattern (`IOptions<T>`) for all app settings — never access `IConfiguration` with raw string keys from business logic.
* `JwtSettings` and `CorsSettings` are the reference examples in `Api/Settings/`.
* In `appsettings.Development.json` set `CorsSettings.AllowedOrigins` to `["*"]`. In production, specify explicit origins.
* Every new `XSettings` class must have a corresponding `XSettingsValidation : IValidateOptions<XSettings>` registered with `.ValidateOnStart()`. This ensures missing or invalid configuration causes an immediate fail on startup, not a runtime crash.
* Never set `RequireHttpsMetadata = false` in the base `appsettings.json` — only in `appsettings.Development.json`.
* Before deploying to production, replace all `REPLACE_WITH_*` placeholders in `appsettings.Production.json`. Never commit real credentials — use environment variables or secrets managers (Azure Key Vault, AWS Secrets Manager).

---

## 11. Authorization — Policies & Roles

The API uses **policy-based authorization** on top of JWT Bearer (Keycloak). Policies are defined in `Api/Authorization/AuthorizationPolicies.cs`.

| Policy constant | Required Keycloak role(s) | Allowed on |
|---|---|---|
| `AuthorizationPolicies.It` | `it` | DELETE endpoints |
| `AuthorizationPolicies.Supervisor` | `it`, `supervisor` | POST, PUT endpoints |
| `AuthorizationPolicies.Standard` | `it`, `supervisor`, `standard` | (informational — GET already requires only `[Authorize]`) |

**How it works:**
1. Keycloak JWTs carry roles inside a nested JSON claim: `{ "realm_access": { "roles": ["it"] } }`.
2. `OnTokenValidated` in `Program.cs` flattens those roles into standard `ClaimTypes.Role` claims so that `RequireRole(...)` works correctly.
3. Policies are registered via `AddAuthorizationBuilder()` in `Program.cs`.
4. Write operations (`POST`, `PUT`) require the `Supervisor` policy; `DELETE` requires `It`.
5. All `GET` operations require only authentication (`[Authorize]`).

**To add a new policy:**
```csharp
// In Program.cs AddAuthorizationBuilder():
.AddPolicy("SuperAdmin", policy => policy.RequireRole("superadmin"))

// In Api/Authorization/AuthorizationPolicies.cs:
public const string SuperAdmin = "SuperAdmin";

// On the controller action:
[Authorize(Policy = AuthorizationPolicies.SuperAdmin)]
```

---

## 12. Testing

All new features must be covered by tests in the appropriate test project:

| Test type | Project | When to add |
|---|---|---|
| Domain logic (entities, value objects) | `Store003Api.UnitTests` | Every entity and validator |
| Handler logic (commands, queries) | `Store003Api.UnitTests` | Every handler, mocking repos via NSubstitute |
| Validator logic | `Store003Api.UnitTests` | Every FluentValidation validator |
| API endpoints (real HTTP + DB) | `Store003Api.IntegrationTests` | Every controller action |

**Coverage matrix (current):**

| Feature | Handler test | Validator test |
|---|---|---|
| `CreateProduct` | ✅ | ✅ |
| `UpdateProduct` | ✅ | ✅ |
| `DeleteProduct` | ✅ | — |
| `GetProductById` | ✅ | — |
| `GetProducts` | ✅ | ✅ |
| `CreateCategory` | ✅ | ✅ |
| `UpdateCategory` | ✅ | ✅ |
| `DeleteCategory` | ✅ | — |
| `GetAllCategories` | ✅ | ✅ |

**Rules:**
* Unit tests use **NSubstitute** for mocking (not Moq). Use `Substitute.For<T>()`.
* Unit tests use **FluentAssertions** — prefer `.Should().Be()` over `Assert.Equal()`.
* Integration tests extend `BaseIntegrationTest` and use `IntegrationTestWebAppFactory` which spins up a real PostgreSQL container via Testcontainers.
* Integration tests are independent — never share state between tests. Use a fresh DB scope per test or clean up in setup/teardown.
* Seeding for integration tests is done by inserting directly via `DbContext`, not by calling the API.
* The GitLab CI pipeline (`.gitlab-ci.yml`) runs all tests automatically on every push. Never merge a branch with failing tests. The `integration-tests` job requires a runner with Docker-in-Docker enabled.
