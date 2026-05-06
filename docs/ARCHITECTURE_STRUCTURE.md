# Architecture Structure

Full breakdown of every layer, project, file, and pattern in **Store003Api**.

---

## Solution Overview

```
Store003Api/
├── Store003Api.Domain/
├── Store003Api.Application/
├── Store003Api.Infrastructure/
├── Store003Api.Api/
├── Store003Api.UnitTests/
├── Store003Api.IntegrationTests/
└── docs/
```

**Dependency rule — strictly inward:**

```
Api → Infrastructure → Application → Domain
```

No layer may reference a layer above it. `Domain` has zero external NuGet dependencies.

---

## Layer 1 — Domain (`Store003Api.Domain`)

The innermost layer. Contains the core business model with no external dependencies.

### Primitives (`Domain/Primitives/`)

| File | Type | Description |
|---|---|---|
| `Entity.cs` | Abstract class | Base for all domain objects mapped to a DB table. Provides: `Id` (Guid), `Status` (StatusDataPolicy), `CreatedAt`, `UpdatedAt`, `SoftDelete()`. Does **not** hold domain events. |
| `AggregateRoot.cs` | Abstract class | Extends `Entity`. Root of a consistency boundary — the only type that can raise domain events via `RaiseDomainEvent()`. Also exposes `GetDomainEvents()` and `ClearDomainEvents()`. |
| `ValueObject.cs` | Abstract class | Base for immutable value types with no identity. Equality is determined component-by-component via `GetEqualityComponents()`. Includes `==`/`!=` overloads. |
| `Result.cs` | Record + class | `Result<TValue>` and `Result` (non-generic). Factory methods: `Success(value)`, `Failure<T>(error)`, `Create<T>(value)` (null → Failure). |
| `ResultExtensions.cs` | Static class | `result.Match(onSuccess, onFailure)` for both `Result<TValue>` and `Result`. Eliminates `if (result.IsSuccess)` branching in controllers. |
| `Error.cs` | Record | Carries `Code`, `Message`, and `ErrorType`. Static factories: `Error.NotFound(...)`, `Error.Conflict(...)`. Sentinels: `Error.None`, `Error.NullValue`. |
| `IDomainEvent.cs` | Interface | Marker interface. All domain events implement this. |
| `PagedResponse.cs` | Generic record | Pagination wrapper. Properties: `Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`, `HasNextPage`, `HasPreviousPage`. |

**`ErrorType` enum:** `None`, `Failure`, `NotFound`, `Conflict`

### Entities (`Domain/Entities/`)

| File | Base class | Key details |
|---|---|---|
| `Category.cs` | `AggregateRoot` | `Name` (max 150), `Description` (max 500), `Products` (navigation). Factory: `Category.Create(name, description)`. |
| `Product.cs` | `AggregateRoot` | `Name` (max 150), `Price` (decimal 18,2), `CategoryId` FK, `Category` (navigation). Factory: `Product.Create(name, price, categoryId)`. Raises `ProductCreatedDomainEvent` on creation. |
| `AuditEntry.cs` | `Entity` | Audit log record. Fields: `EntityName`, `Action`, `Timestamp`, `ChangedById`, `ChangedBy`, `PrimaryKey`, `OldValues`, `NewValues`, `AffectedColumns`. |

### Domain Events (`Domain/Entities/Events/`)

| File | Description |
|---|---|
| `ProductCreatedDomainEvent.cs` | `record(Guid ProductId) : IDomainEvent`. Raised by `Product.Create()`. |

### Enums (`Domain/Enums/`)

`StatusDataPolicy`: `Active = 1`, `Inactive = 2`, `Deleted = 3`

### Repository Interfaces (`Domain/Repositories/`)

| Interface | Description |
|---|---|
| `IRepository<T>` | Generic CRUD: `GetByIdAsync`, `GetAllAsync`, `GetPagedAsync`, `AddAsync`, `Update`, `Delete` |
| `IProductRepository` | Extends `IRepository<Product>` |
| `ICategoryRepository` | Extends `IRepository<Category>` |
| `IUnitOfWork` | `SaveChangesAsync()` — also dispatches domain events |

---

## Layer 2 — Application (`Store003Api.Application`)

Use cases, CQRS pipeline, abstractions, validators. Depends only on `Domain`.

### Custom Mediator (`Application/Mediator/`)

Zero external dependencies. No MediatR.

| File | Description |
|---|---|
| `IRequest<TResponse>.cs` | Marker interface for all commands and queries |
| `IRequestHandler<TRequest, TResponse>.cs` | `Handle(request, ct)` — one per request type |
| `IPipelineBehavior<TRequest, TResponse>.cs` | `Handle(request, next, ct)` — wraps handler execution |
| `RequestHandlerDelegate<TResponse>.cs` | `delegate Task<TResponse>()` — passed to behaviors as `next` |
| `IMediator.cs` | `Send<TResponse>(IRequest<TResponse>, ct)` |
| `Mediator.cs` | Resolves handler + behaviors from DI. Caches wrappers in `ConcurrentDictionary` for performance. |
| `Unit.cs` | Void return value for commands that produce no value |

**Pipeline execution order** (outermost first):
```
LoggingBehavior → ValidationBehavior → Handler
```

### Application Abstractions (`Application/Abstractions/`)

| Interface | Lifetime | Description |
|---|---|---|
| `IDateTimeProvider` | Singleton | `UtcNow` (UTC) + `Now` (America/Phoenix, UTC-7 fixed). Enables deterministic unit testing. |
| `ICurrentUserService` | Scoped | `UserId` and `UserName` from the current HTTP context. |
| `IDomainEventDispatcher` | Scoped | Finds and invokes all `IDomainEventHandler<T>` for a given event via DI. |
| `IDomainEventHandler<T>` | Scoped | Implement per domain event type. |

### Pipeline Behaviors (`Application/Behaviors/`)

**`LoggingBehavior<TRequest, TResponse>`** — outermost:
- Logs request name + `ICurrentUserService.UserName`
- Logs elapsed milliseconds on success; logs exception + elapsed on error

**`ValidationBehavior<TRequest, TResponse>`**:
- Collects all `IValidator<TRequest>` registered via DI
- Runs them in parallel via `Task.WhenAll`
- Throws `ValidationException` if any fail → caught by `ExceptionHandlingMiddleware` → HTTP 400

### Custom Exception (`Application/Exceptions/`)

**`ValidationException`** — groups `ValidationFailure` objects by property name into `IDictionary<string, string[]> Errors`.

### Features — Vertical Slice Architecture (`Application/Features/`)

Organized by entity. Each slice is self-contained.

```
Features/
├── Products/
│   ├── Commands/
│   │   ├── CreateProduct/   Command.cs · Handler.cs · Validator.cs
│   │   ├── UpdateProduct/   Command.cs · Handler.cs · Validator.cs
│   │   └── DeleteProduct/   Command.cs · Handler.cs
│   ├── Queries/
│   │   ├── GetProducts/     Query.cs · Handler.cs · Validator.cs
│   │   └── GetProductById/  Query.cs · Handler.cs
│   ├── DTOs/
│   │   ├── ProductDto.cs
│   │   └── ProductMappings.cs   ← static ToDto() extension
│   └── Events/
│       └── ProductCreatedDomainEventHandler.cs
└── Categories/
    ├── Commands/
    │   ├── CreateCategory/  Command.cs · Handler.cs · Validator.cs
    │   ├── UpdateCategory/  Command.cs · Handler.cs · Validator.cs
    │   └── DeleteCategory/  Command.cs · Handler.cs
    ├── Queries/
    │   └── GetAllCategories/ Query.cs · Handler.cs · Validator.cs
    └── DTOs/
        ├── CategoryDto.cs
        └── CategoryMappings.cs
```

**Return types:**

| Operation | Return type |
|---|---|
| Create command | `IRequest<Result<Guid>>` |
| Update / Delete command | `IRequest<Result<Unit>>` |
| Get by ID query | `IRequest<Result<Dto>>` |
| Get paged query | `IRequest<Result<PagedResponse<Dto>>>` |

### Dependency Injection (`Application/DependencyInjection.cs`)

```csharp
services.AddValidatorsFromAssembly(assembly);          // all FluentValidation validators
// auto-scans and registers all IRequestHandler<,>
services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));    // 1st (outermost)
services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)); // 2nd
services.AddTransient<IMediator, Mediator>();
```

---

## Layer 3 — Infrastructure (`Store003Api.Infrastructure`)

Implements all abstractions defined in `Domain` and `Application`. Contains EF Core, repositories, services.

### DbContext (`Persistence/ApplicationDbContext.cs`)

`DbSet<Product>`, `DbSet<Category>`, `DbSet<AuditEntry>`. Loads all `IEntityTypeConfiguration<T>` from the assembly via `ApplyConfigurationsFromAssembly`.

### Entity Configurations (`Persistence/Configurations/`)

| File | Table | Key rules |
|---|---|---|
| `CategoryConfiguration.cs` | `categories` | snake_case columns; `HasQueryFilter(status != Deleted)` |
| `ProductConfiguration.cs` | `products` | snake_case columns; `HasQueryFilter(status != Deleted)`; FK `category_id → categories.id` with `OnDelete(Restrict)` |
| `AuditEntryConfiguration.cs` | `audit_entries` | No query filter — full audit log |

- All columns use `snake_case`
- `price` → `HasPrecision(18, 2)`
- `ON DELETE RESTRICT` prevents hard-deleting a category that still has products

### AuditInterceptor (`Persistence/Interceptors/AuditInterceptor.cs`)

Scoped `SaveChangesInterceptor`. On every `SavingChangesAsync`:
- Sets `CreatedAt` (UTC via `IDateTimeProvider.UtcNow`) on `Added` entities
- Sets `UpdatedAt` (UTC) on `Modified` entities
- Sets `ChangedById` from `ICurrentUserService.UserId` (JWT `sub` claim — immutable)
- Sets `ChangedBy` from `ICurrentUserService.UserName`
- Builds one `AuditEntry` per changed entity with full old/new value diffs serialized as JSON

### Repositories (`Persistence/Repositories/`)

| File | Description |
|---|---|
| `Repository<T>.cs` | Generic implementation. Read methods (`GetByIdAsync`, `GetAllAsync`, `GetPagedAsync`) all use `AsNoTracking()`. Write methods (`AddAsync`, `Update`, `Delete`) use default tracking. |
| `ProductRepository.cs` | Extends `Repository<Product>`, implements `IProductRepository`. Specialized queries (filters, sort, pagination). |
| `CategoryRepository.cs` | Extends `Repository<Category>`, implements `ICategoryRepository`. Specialized queries. |

### UnitOfWork (`Persistence/UnitOfWork.cs`)

1. Collects domain events from all `Entries<AggregateRoot>()`
2. Clears them from entities (prevents re-processing on retry)
3. Calls `DbContext.SaveChangesAsync()`
4. Dispatches each domain event via `IDomainEventDispatcher`

### Data Seeding (`Persistence/Seeders/` + `ApplicationDbContextSeed.cs`)

| File | Description |
|---|---|
| `CategorySeeder.cs` | Inserts sample categories. Guarded with `if (!context.Categories.Any())`. |
| `ProductSeeder.cs` | Inserts sample products. Guarded similarly. |
| `ApplicationDbContextSeed.cs` | `SeedSampleDataAsync()` — calls seeders in dependency order (categories first). Called on startup in Development. |

### Infrastructure Services (`Services/`)

| Service | Lifetime | Description |
|---|---|---|
| `DateTimeProvider.cs` | Singleton | `UtcNow` = `DateTime.UtcNow`; `Now` = local time in America/Phoenix (UTC-7, no DST) |
| `CurrentUserService.cs` | Scoped | Reads `UserId` and `UserName` from `IHttpContextAccessor` |
| `DomainEventDispatcher.cs` | Scoped | Resolves `IDomainEventHandler<T>` via `IServiceProvider` and invokes them |

### EF Core Resilience

`EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: 10s)` on the Npgsql provider. Transient PostgreSQL failures are retried with exponential backoff before surfacing as 500.

### Dependency Injection (`Infrastructure/DependencyInjection.cs`)

```csharp
services.AddHttpContextAccessor();
services.AddScoped<ICurrentUserService, CurrentUserService>();
services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
services.AddScoped<AuditInterceptor>();                         // scoped (needs ICurrentUserService)
services.AddDbContext<ApplicationDbContext>(... UseNpgsql + AddInterceptors + EnableRetryOnFailure);
services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
services.AddScoped<IUnitOfWork, UnitOfWork>();
services.AddScoped<IProductRepository, ProductRepository>();
services.AddScoped<ICategoryRepository, CategoryRepository>();
// Domain event handlers
services.AddScoped<IDomainEventHandler<ProductCreatedDomainEvent>, ProductCreatedDomainEventHandler>();
```

---

## Layer 4 — API (`Store003Api.Api`)

Presentation layer. Controllers, middleware, settings, startup wiring.

### Authorization (`Api/Authorization/`)

**`AuthorizationPolicies.cs`** — string constants for named policies:

| Constant | Policy name | Required Keycloak role(s) | Applied to |
|---|---|---|---|
| `It` | `"It"` | `it` | DELETE endpoints |
| `Supervisor` | `"Supervisor"` | `it`, `supervisor` | POST, PUT endpoints |
| `Standard` | `"Standard"` | `it`, `supervisor`, `standard` | (informational) |

Keycloak JWTs embed roles as `{ "realm_access": { "roles": ["it"] } }`. `OnTokenValidated` in `Program.cs` flattens them into `ClaimTypes.Role` claims.

### Controllers (`Api/Controllers/`)

| File | Description |
|---|---|
| `ApiController.cs` | Abstract base. Injects `IMediator`. Exposes `HandleFailure(error)` which maps `ErrorType` → HTTP status: `NotFound → 404`, `Conflict → 409`, other → 400. |
| `ProductsController.cs` | Endpoints: `GET /api/v1/products`, `GET /api/v1/products/{id}`, `POST`, `PUT/{id}`, `DELETE/{id}`. All use `result.Match(onSuccess, HandleFailure)`. |
| `CategoriesController.cs` | Endpoints: `GET /api/v1/categories`, `POST`, `PUT/{id}`, `DELETE/{id}`. Same pattern. |

All actions are decorated with `[ProducesResponseType]` for accurate Swagger documentation. Write operations carry `[Authorize(Policy = AuthorizationPolicies.X)]`. GETs require only `[Authorize]`.

### Middleware (`Api/Middleware/`)

| File | Order | Description |
|---|---|---|
| `SecurityHeadersMiddleware.cs` | 1st | Adds OWASP headers (`X-Content-Type-Options`, `X-Frame-Options: DENY`, `X-XSS-Protection`, `Referrer-Policy`, `Permissions-Policy`). Removes `Server` and `X-Powered-By`. |
| `CorrelationIdMiddleware.cs` | 2nd | Reads `X-Correlation-ID` from the request or generates a new GUID. Pushes it into the Serilog log context and echoes it in the response header. |
| `ExceptionHandlingMiddleware.cs` | After auth | Maps exceptions to HTTP responses using RFC 7807 `ProblemDetails`: `ValidationException → 400`, `OperationCanceledException → 499` (silent), unhandled → 500. |

### Settings (`Api/Settings/`)

| File | Description |
|---|---|
| `JwtSettings.cs` | `Authority`, `Audience`, `RequireHttpsMetadata`. Bound via `IOptions<JwtSettings>`. |
| `JwtSettingsValidation.cs` | `IValidateOptions<JwtSettings>`. Fails fast at startup if `Authority` or `Audience` are empty. |
| `CorsSettings.cs` | `AllowedOrigins string[]`. Empty or `["*"]` → `AllowAnyOrigin` (Development). Explicit list → `WithOrigins(...)` (Production). |
| `ObservabilitySettings.cs` | `ServiceName`, `OtlpEndpoint`, `EnableConsoleExporter`. Controls OpenTelemetry export. |

### Configuration Files (`Api/`)

| File | Purpose |
|---|---|
| `appsettings.json` | Base config — production-safe defaults (`RequireHttpsMetadata: true`) |
| `appsettings.Development.json` | Dev overrides — local DB, `RequireHttpsMetadata: false`, `AllowedOrigins: ["*"]` |
| `appsettings.Production.json` | Production template — replace all `REPLACE_WITH_*` placeholders before deploying |

### Program.cs — Startup

**Service registration order:**
```
Serilog → ForwardedHeaders → JwtSettings (ValidateOnStart) → CorsSettings → ObservabilitySettings
→ OpenTelemetry (Traces: ASP.NET Core + HTTP + EF Core | Metrics: Prometheus)
→ Controllers (camelCase JSON + JsonStringEnumConverter) → API Versioning
→ CORS → Rate Limiting (100 req/min) → Response Compression (Brotli + Gzip)
→ Swagger (JWT) → JWT Auth (Keycloak) → AddApplication() → AddInfrastructure()
→ Health Checks (NpgSql + Keycloak OIDC)
```

**Middleware pipeline order (matters):**
```
ForwardedHeaders → SecurityHeadersMiddleware → CorrelationIdMiddleware
→ ResponseCompression → SerilogRequestLogging → HttpsRedirection → CORS → RateLimiter
→ ExceptionHandlingMiddleware → Authentication → Authorization
→ /health/live (public) → /health/ready (auth) → Controllers
```

---

## Test Projects

### `Store003Api.UnitTests`

Framework: **xUnit + NSubstitute + FluentAssertions**. No I/O, no Docker required.

```
Domain/Entities/
├── ProductTests.cs       ← entity invariants, factory method, soft delete
└── CategoryTests.cs

Application/Features/
├── Products/
│   ├── CreateProductCommandHandlerTests.cs
│   ├── CreateProductCommandValidatorTests.cs
│   ├── UpdateProductCommandHandlerTests.cs
│   ├── UpdateProductCommandValidatorTests.cs
│   ├── DeleteProductCommandHandlerTests.cs
│   ├── GetProductByIdQueryHandlerTests.cs
│   ├── GetProductsQueryHandlerTests.cs
│   └── GetProductsQueryValidatorTests.cs
└── Categories/
    ├── CreateCategoryCommandHandlerTests.cs
    ├── CreateCategoryCommandValidatorTests.cs
    ├── UpdateCategoryCommandHandlerTests.cs
    ├── UpdateCategoryCommandValidatorTests.cs
    ├── DeleteCategoryCommandHandlerTests.cs
    ├── GetAllCategoriesQueryHandlerTests.cs
    └── GetAllCategoriesQueryValidatorTests.cs
```

### `Store003Api.IntegrationTests`

Framework: **Testcontainers.PostgreSql + WebApplicationFactory**. Requires Docker Desktop.

```
Infrastructure/
├── IntegrationTestWebAppFactory.cs   ← spins up PostgreSQL container, applies migrations
└── BaseIntegrationTest.cs            ← base class, provides HttpClient + DbContext scope

Api/Products/
└── GetProductByIdTests.cs
```

Each test is isolated — fresh DB scope per test class. Seeding done directly via `DbContext`, never through the API.

---

## Docker Compose Services

| Service | Image | Port | Notes |
|---|---|---|---|
| `db` | `postgres:15-alpine` | 5432 | Healthcheck active; API waits `condition: service_healthy` |
| `keycloak` | Keycloak | 8081→8080 | API depends `condition: service_started` |
| `jaeger` | `jaeger-all-in-one:1.57` | 16686 (UI), 4317 (OTLP) | Receives traces from API |
| `api` | (built from Dockerfile) | 8080 | Settings injected via env vars |

Hot-reload: `docker-compose -f docker-compose.yml -f docker-compose.dev.yml up` — mounts source code and runs `dotnet watch`.

---

## CI/CD — GitLab CI (`.gitlab-ci.yml`)

| Job | Stage | Description |
|---|---|---|
| `build` | build | `dotnet restore` + `dotnet build -c Release`. Artifacts shared with next stage. |
| `unit-tests` | test | Runs `Store003Api.UnitTests`. TRX results + coverage as artifacts. |
| `integration-tests` | test | Runs `Store003Api.IntegrationTests` with Docker-in-Docker (Testcontainers). |
| `docker-build` | docker | `docker build` validates the Dockerfile; push to GitLab Container Registry is opt-in. |

**Runner requirements:** `integration-tests` and `docker-build` require `privileged = true` (Docker-in-Docker).

---

## Patterns Summary

| Pattern | Where |
|---|---|
| Clean Architecture | 4-layer project separation, strict inward dependency rule |
| Domain-Driven Design | Factory methods, private setters, encapsulated invariants |
| CQRS | `Application/Features/[Entity]/Commands/` and `/Queries/` via custom Mediator |
| Vertical Slice | One folder per entity feature, co-locating Command/Query/DTO/Validator |
| Repository + Unit of Work | `Domain/Repositories/` interfaces; `Infrastructure/Persistence/` implementations |
| Result Pattern | All handlers return `Result<T>`; controllers use `result.Match()` |
| Pipeline Behaviors | `LoggingBehavior` → `ValidationBehavior` → Handler |
| Domain Events | Raised inside `AggregateRoot` methods; dispatched by `UnitOfWork` after save |
| Soft Delete | `SoftDelete()` sets `Status = Deleted`; `HasQueryFilter` excludes globally |
| Audit Trail | `AuditInterceptor` captures old/new diffs on every `SaveChanges` |
| Options Pattern | `IOptions<T>` + `IValidateOptions<T>` with `ValidateOnStart()` |
| Policy-based Auth | `AuthorizationPolicies` constants; Keycloak roles flattened to `ClaimTypes.Role` |
