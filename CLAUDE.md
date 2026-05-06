# CLAUDE.md — Store003Api Architecture Reference

Enterprise-ready .NET 10 REST API template following **Clean Architecture**, **Domain-Driven Design (DDD)**, and **CQRS** with a custom built-in Mediator (no external MediatR dependency).

---

## Architecture

**Clean Architecture** with strict inward dependency flow:

```
Api → Infrastructure → Application → Domain
```

- `Domain` — zero external dependencies. Entities, interfaces, primitives.
- `Application` — CQRS handlers, DTOs, validators, abstractions, behaviors. Depends only on Domain.
- `Infrastructure` — EF Core, PostgreSQL, repositories, services. Depends on Domain + Application.
- `Api` — Controllers, middleware, settings, DI wiring. Depends on all layers.

Also follows **DDD** (factory methods, private setters, encapsulated invariants) and **Vertical Slice** organization under `Features/[Entity]/`.

---

## Tech Stack

| Technology | Version | Purpose |
|---|---|---|
| .NET | 10.0 | Runtime |
| ASP.NET Core | 10.0 | Web framework |
| Entity Framework Core + Npgsql | 10.0 / 10.0.1 | ORM + PostgreSQL provider |
| FluentValidation | 12.1.1 | Command/Query validation |
| Serilog | 10.0.0 | Structured logging (file + console) |
| Swashbuckle (Swagger) | 7.2.0 | API documentation |
| Asp.Versioning.Mvc | 8.1.1 | API versioning |
| JWT Bearer (Keycloak OIDC) | 10.0.2 | Authentication |
| OpenTelemetry | 1.15.x | Distributed tracing + Prometheus metrics |
| Docker + Docker Compose | — | Containerization (includes Jaeger for local tracing) |
| xUnit + NSubstitute + FluentAssertions | 2.9 / 5.3 / 6.12 | Unit testing |
| Testcontainers.PostgreSql | 4.1 | Integration testing against real PostgreSQL |

> **No MediatR.** CQRS is implemented via the custom `Store003Api.Application.Mediator` namespace.

---

## Solution Structure

```
Store003Api/
├── Store003Api.Domain/
│   ├── Entities/          Category, Product, AuditEntry
│   ├── Enums/             StatusDataPolicy
│   ├── Primitives/        Entity, Result<T>, Error, IDomainEvent, PagedResponse, ResultExtensions
│   └── Repositories/      IRepository<T>, IProductRepository, ICategoryRepository, IUnitOfWork
├── Store003Api.Application/
│   ├── Abstractions/      IDateTimeProvider, ICurrentUserService, IDomainEventDispatcher, IDomainEventHandler<T>
│   ├── Behaviors/         LoggingBehavior<,>, ValidationBehavior<,>
│   ├── Exceptions/        ValidationException
│   ├── Features/          [Vertical Slices — see below]
│   ├── Mediator/          IRequest, IRequestHandler, IPipelineBehavior, IMediator, Mediator, Unit
│   └── DependencyInjection.cs
├── Store003Api.Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/  CategoryConfiguration, ProductConfiguration, AuditEntryConfiguration
│   │   ├── Interceptors/    AuditInterceptor
│   │   ├── Migrations/      Initial (20260322211608)
│   │   ├── Repositories/    Repository<T>, ProductRepository, CategoryRepository
│   │   ├── Seeders/         CategorySeeder, ProductSeeder
│   │   ├── ApplicationDbContext.cs
│   │   ├── ApplicationDbContextSeed.cs
│   │   └── UnitOfWork.cs
│   ├── Services/            DateTimeProvider, CurrentUserService, DomainEventDispatcher
│   └── DependencyInjection.cs
├── Store003Api.Api/
│   ├── Authorization/       AuthorizationPolicies (It, Supervisor, Standard constants)
│   ├── Controllers/         ApiController (base), ProductsController, CategoriesController
│   ├── Middleware/           SecurityHeadersMiddleware, CorrelationIdMiddleware, ExceptionHandlingMiddleware
│   ├── Settings/            JwtSettings, JwtSettingsValidation, CorsSettings, ObservabilitySettings
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── Program.cs
├── Store003Api.UnitTests/
│   ├── Domain/Entities/     ProductTests, CategoryTests
│   └── Application/Features/
│       ├── Products/   CreateProduct*, UpdateProduct*, DeleteProduct*, GetProductById*, GetProducts* (Handler + Validator)
│       └── Categories/ CreateCategory*, UpdateCategory*, DeleteCategory*, GetAllCategories* (Handler + Validator)
├── Store003Api.IntegrationTests/
│   ├── Infrastructure/      IntegrationTestWebAppFactory, BaseIntegrationTest
│   └── Api/Products/        GetProductByIdTests
└── docs/
    ├── SETUP.md
    ├── PROJECT_RULES.md
    ├── GLOSSARY.md
    ├── ARCHITECTURE_DIAGRAM.md
    └── ARCHITECTURE_STRUCTURE.md
```

---

## Layer 1 — Domain (`Store003Api.Domain`)

Zero external NuGet dependencies.

### Primitives

**`Entity`** (`Primitives/Entity.cs`) — base class for all domain objects mapped to a table:
- `Id` (Guid), `Status` (StatusDataPolicy), `CreatedAt`, `UpdatedAt`
- `SoftDelete()` → sets `Status = Deleted`
- Does **not** hold domain events. Use `AggregateRoot` when events are needed.

**`AggregateRoot`** (`Primitives/AggregateRoot.cs`) — extends `Entity`, adds domain event collection:
- `RaiseDomainEvent(event)`, `GetDomainEvents()`, `ClearDomainEvents()`
- `Category` and `Product` inherit `AggregateRoot`; `AuditEntry` inherits `Entity` directly.

**`ValueObject`** (`Primitives/ValueObject.cs`) — base class for immutable value types:
- Equality by value via `GetEqualityComponents()`
- `==` / `!=` operator overloads and `GetHashCode` included
- Use for concepts like `Money`, `Email`, `Address` — no identity, no Id.

**`Result<TValue>` / `Result`** (`Primitives/Result.cs`)
```csharp
Result.Success(value)           // Result<TValue>
Result.Failure<TValue>(error)   // Result<TValue>
Result.Create<TValue>(value)    // null → Failure(Error.NullValue)
```

**`ResultExtensions`** (`Primitives/ResultExtensions.cs`)
```csharp
result.Match(value => Ok(value), error => HandleFailure(error))   // Result<TValue>
result.Match(() => NoContent(),  error => HandleFailure(error))   // Result
```
Used in all controllers to eliminate `if (result.IsSuccess)` branching.

**`Error`** (`Primitives/Error.cs`)
```csharp
Error.NotFound("Category.NotFound", "message")  // → 404
Error.Conflict("X.Conflict",       "message")   // → 409
Error.None / Error.NullValue                     // sentinels
```
`ErrorType` enum: `None`, `Failure`, `NotFound`, `Conflict`

**`IDomainEvent`** — marker interface. All domain events implement this.

**`PagedResponse<T>`** — `Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`, `HasNextPage`, `HasPreviousPage`

### Entities

**`Category`** — inherits `AggregateRoot`. `Name` (max 150), `Description` (max 500), `Products` nav collection. Factory: `Category.Create(name, description)`.

**`Product`** — inherits `AggregateRoot`. `Name` (max 150), `Price` (decimal 18,2), `CategoryId` FK, `Category` nav. Factory: `Product.Create(name, price, categoryId)`. Raises `ProductCreatedDomainEvent` on creation.

**`AuditEntry`** — inherits `Entity` directly (no domain events needed). Fields: `Id`, `EntityName`, `Action`, `Timestamp`, `ChangedById`, `ChangedBy`, `PrimaryKey`, `OldValues`, `NewValues`, `AffectedColumns`.

### Domain Events (`Domain/Entities/Events/`)

**`ProductCreatedDomainEvent`** — raised by `Product.Create()`. Handler logs the event; extend to send notifications, update read models, or publish integration events.

### Enums

`StatusDataPolicy`: `Active = 1`, `Inactive = 2`, `Deleted = 3`

### Repository Interfaces

```csharp
IRepository<T>        // GetByIdAsync, GetAllAsync, GetPagedAsync, AddAsync, Update, Delete
IProductRepository    // : IRepository<Product>
ICategoryRepository   // : IRepository<Category>
IUnitOfWork           // SaveChangesAsync() — also dispatches domain events
```

---

## Layer 2 — Application (`Store003Api.Application`)

### Custom Mediator (`Application/Mediator/`)

| File | Description |
|---|---|
| `IRequest<TResponse>` | Marker for requests |
| `IRequestHandler<TRequest, TResponse>` | `Handle(request, ct)` |
| `IPipelineBehavior<TRequest, TResponse>` | `Handle(request, next, ct)` |
| `RequestHandlerDelegate<TResponse>` | `delegate Task<TResponse>()` |
| `IMediator` | `Send<TResponse>(IRequest<TResponse>, ct)` |
| `Mediator` | Resolves handler + behaviors from DI; caches wrappers in `ConcurrentDictionary` |
| `Unit` | Void return value for commands |

**Pipeline execution order** (first registered = outermost):
```
LoggingBehavior → ValidationBehavior → Handler
```

### Application Abstractions (`Application/Abstractions/`)

| Interface | Implementation | Purpose |
|---|---|---|
| `IDateTimeProvider` | `DateTimeProvider` (singleton) | `UtcNow` (UTC) + `Now` (America/Phoenix, UTC-7 fixed) — enables testing |
| `ICurrentUserService` | `CurrentUserService` (scoped) | Reads `UserId`/`UserName` from `IHttpContextAccessor` |
| `IDomainEventDispatcher` | `DomainEventDispatcher` (scoped) | Finds and invokes `IDomainEventHandler<T>` via DI |
| `IDomainEventHandler<T>` | implement per event | Called by dispatcher after save |

### Pipeline Behaviors (`Application/Behaviors/`)

**`LoggingBehavior<TRequest, TResponse>`** (outermost):
- Logs request name + `ICurrentUserService.UserName`
- Logs elapsed ms on success; logs exception + elapsed on error

**`ValidationBehavior<TRequest, TResponse>`**:
- Runs all `IValidator<TRequest>` in parallel
- Throws `ValidationException` (→ `ExceptionHandlingMiddleware` → HTTP 400) if any fail

### Features (Vertical Slice Architecture)

```
Features/[Entity]/
├── Commands/
│   ├── Create[Entity]/   Command.cs (IRequest<Result<Guid>>), Handler.cs, Validator.cs
│   ├── Update[Entity]/   Command.cs (IRequest<Result<Unit>>), Handler.cs, Validator.cs
│   └── Delete[Entity]/   Command.cs (IRequest<Result<Unit>>), Handler.cs
├── Queries/
│   ├── GetAll[Entity]/   Query.cs (IRequest<Result<PagedResponse<Dto>>>), Handler.cs, Validator.cs
│   └── Get[Entity]ById/  Query.cs (IRequest<Result<Dto>>),                Handler.cs
└── DTOs/
    ├── [Entity]Dto.cs
    └── [Entity]Mappings.cs  ← static ToDto() extension
```

Query validators enforce: `page >= 1`, `pageSize` between 1 and 100. Additional query params (`search`, `sortField`, `sortOrder`, `status`, `categoryId`, `minPrice`, `maxPrice`) are optional and unvalidated — invalid values are ignored silently.

### Dependency Injection

```csharp
services.AddValidatorsFromAssembly(assembly);
// Auto-scans and registers all IRequestHandler<,>
services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));   // 1st
services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)); // 2nd
services.AddTransient<IMediator, Mediator>();
```

---

## Layer 3 — Infrastructure (`Store003Api.Infrastructure`)

### Persistence

**`ApplicationDbContext`** — `DbSet<Product>`, `DbSet<Category>`, `DbSet<AuditEntry>`. Loads all `IEntityTypeConfiguration<T>` from assembly.

**Entity Configurations** (`Persistence/Configurations/`):

| File | Table | Notes |
|---|---|---|
| `CategoryConfiguration` | `categories` | `HasQueryFilter(status != Deleted)` |
| `ProductConfiguration` | `products` | `HasQueryFilter(status != Deleted)`, FK `RESTRICT` |
| `AuditEntryConfiguration` | `audit_entries` | No filter — plain audit log |

- All columns use `snake_case`
- FK `products.category_id → categories.id` with `OnDelete(Restrict)` — PostgreSQL blocks hard-deletes of categories that have products
- `price` → `HasPrecision(18, 2)`

**`AuditInterceptor`** (scoped — allows injection of scoped `ICurrentUserService`):
- Uses `IDateTimeProvider.UtcNow` for DB timestamps (PostgreSQL `timestamp with time zone` requires UTC)
- Sets `ChangedById` from `ICurrentUserService.UserId` (immutable JWT `sub` claim)
- Sets `ChangedBy` from `ICurrentUserService.UserName`
- Sets `CreatedAt` on `Added`, `UpdatedAt` on `Modified`
- Captures full old/new value diffs as JSON in `audit_entries`

**`Repository<T>`** — All read methods use `AsNoTracking()` (`GetByIdAsync`, `GetAllAsync`, `GetPagedAsync`). Write methods (`AddAsync`, `Update`, `Delete`) use default tracking so EF Core can detect changes correctly.

**`UnitOfWork`**:
1. Collects domain events from all tracked entities
2. Clears them (prevents re-processing on retry)
3. Calls `SaveChangesAsync`
4. Dispatches each domain event via `IDomainEventDispatcher`

### EF Core Resilience

`EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: 10s)` is configured on the Npgsql provider. Transient PostgreSQL connection failures (timeouts, brief restarts) are automatically retried up to 3 times with exponential backoff before bubbling up as a 500.

### Infrastructure Services

| Service | Lifetime | Description |
|---|---|---|
| `DateTimeProvider` | Singleton | `UtcNow` → `DateTime.UtcNow`; `Now` → local time in America/Phoenix (UTC-7, no DST) |
| `CurrentUserService` | Scoped | Reads from `IHttpContextAccessor` |
| `DomainEventDispatcher` | Scoped | Resolves `IDomainEventHandler<T>` via `IServiceProvider` |

### Dependency Injection

```csharp
services.AddHttpContextAccessor();
services.AddScoped<ICurrentUserService, CurrentUserService>();
services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
services.AddScoped<AuditInterceptor>();    // scoped, not singleton
services.AddDbContext<ApplicationDbContext>(...UseNpgsql + AddInterceptors(interceptor));
services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
services.AddScoped<IUnitOfWork, UnitOfWork>();
services.AddScoped<IProductRepository, ProductRepository>();
services.AddScoped<ICategoryRepository, CategoryRepository>();
```

---

## Layer 4 — API (`Store003Api.Api`)


### Authorization (`Api/Authorization/`)

**`AuthorizationPolicies`** — constants for named policies registered in `Program.cs`:

| Constant | Policy name | Required Keycloak role(s) | Applied to |
|---|---|---|---|
| `It` | `"It"` | `it` | DELETE endpoints |
| `Supervisor` | `"Supervisor"` | `it`, `supervisor` | POST, PUT endpoints |
| `Standard` | `"Standard"` | `it`, `supervisor`, `standard` | (informational) |

Keycloak JWTs carry roles as `{ "realm_access": { "roles": ["it"] } }`. `OnTokenValidated` in `Program.cs` flattens them into `ClaimTypes.Role` claims so `RequireRole` works.

### Controllers

**`ApiController`** (base) — injects `IMediator`, exposes `HandleFailure(error)`:
```csharp
ErrorType.NotFound → 404
ErrorType.Conflict → 409
_                  → 400
```

Controllers use `result.Match(onSuccess, HandleFailure)` — no `if/else` branching.
All actions are decorated with `[ProducesResponseType]` for accurate Swagger documentation.
Write operations carry an additional `[Authorize(Policy = AuthorizationPolicies.X)]` — GETs require only the base `[Authorize]`.

### Settings (`Api/Settings/`)

**`JwtSettings`** — `Authority`, `Audience`, `RequireHttpsMetadata`. Bound via `IOptions<JwtSettings>` and read directly in `Program.cs` for bootstrapping.

**`JwtSettingsValidation`** — implements `IValidateOptions<JwtSettings>`. Validates that `Authority` and `Audience` are non-empty **at startup** (`ValidateOnStart()`). The app fails fast with a clear error instead of crashing at runtime.

**`CorsSettings`** — `AllowedOrigins string[]`.
- Empty or `["*"]` → `AllowAnyOrigin` (Development)
- Explicit list → `WithOrigins(...)` (Production)

### Middleware

**`SecurityHeadersMiddleware`** — first in the pipeline. Adds `X-Content-Type-Options`, `X-Frame-Options: DENY`, `X-XSS-Protection`, `Referrer-Policy`, `Permissions-Policy`. Removes `Server` and `X-Powered-By`.

**`CorrelationIdMiddleware`** — reads `X-Correlation-ID` from the request or generates a new GUID. Pushes it to Serilog log context and echoes it in the response header. Enables end-to-end request tracing across logs.

**`ExceptionHandlingMiddleware`**:
- `ValidationException` → `400 ValidationProblemDetails` (grouped errors by property)
- `OperationCanceledException` → 499, no log (client cancelled)
- Unhandled exceptions → `500 ProblemDetails` (RFC 7807) + Serilog error log

### Available Endpoints

| Method | Route | Command/Query | Required policy |
|---|---|---|---|
| GET | `/api/v1/categories` | `GetAllCategoriesQuery` | `[Authorize]` |
| POST | `/api/v1/categories` | `CreateCategoryCommand` | `Supervisor` |
| PUT | `/api/v1/categories/{id}` | `UpdateCategoryCommand` | `Supervisor` |
| DELETE | `/api/v1/categories/{id}` | `DeleteCategoryCommand` | `It` |
| GET | `/api/v1/products` | `GetProductsQuery` | `[Authorize]` |
| GET | `/api/v1/products/{id}` | `GetProductByIdQuery` | `[Authorize]` |
| POST | `/api/v1/products` | `CreateProductCommand` | `Supervisor` |
| PUT | `/api/v1/products/{id}` | `UpdateProductCommand` | `Supervisor` |
| DELETE | `/api/v1/products/{id}` | `DeleteProductCommand` | `It` |

**GET /categories params:** `page`, `pageSize`, `search` (name/description), `sortField` (name|description), `sortOrder` (asc|desc), `status` (comma-separated: Active,Inactive)

**GET /products params:** `page`, `pageSize`, `search` (name), `sortField` (name|price), `sortOrder` (asc|desc), `status` (comma-separated: Active,Inactive), `categoryId` (comma-separated GUIDs), `minPrice`, `maxPrice`
| GET | `/health/live` | Liveness probe (always 200, public) | anonymous |
| GET | `/health/ready` | Readiness probe (PostgreSQL + Keycloak, requires JWT, JSON body) | `[Authorize]` |

### Program.cs — Startup Pipeline

**Service registration:**
```
Serilog → ForwardedHeaders → JwtSettings (ValidateOnStart) → CorsSettings
→ OpenTelemetry (Traces: ASP.NET Core + HTTP + EF Core | Metrics: Prometheus)
→ Controllers (camelCase JSON + JsonStringEnumConverter) → API Versioning
→ CORS → Rate Limiting (100 req/min) → Response Compression (Brotli + Gzip)
→ Swagger (JWT) → JWT Auth (Keycloak) → AddApplication() → AddInfrastructure()
→ Health Checks (NpgSql + Keycloak OIDC)
```

**Middleware pipeline (order matters):**
```
ForwardedHeaders → SecurityHeadersMiddleware → CorrelationIdMiddleware
→ ResponseCompression → SerilogRequestLogging → HttpsRedirection → CORS → RateLimiter
→ ExceptionHandlingMiddleware → Authentication → Authorization
→ /health/live (public) → /health/ready (auth) → Controllers
```

---

## Cross-Cutting Patterns

### Result Pattern

```csharp
// Handler — always return Result, never throw for business failures
return Result.Success(entity.Id);
return Result.Success(Unit.Value);
return Result.Failure<Guid>(Error.NotFound("Product.NotFound", "Product not found."));

// Controller — use Match
return result.Match(
    id  => CreatedAtAction(nameof(GetById), new { id }, id),
    err => HandleFailure(err));
```

### Soft Delete

`entity.SoftDelete()` sets `Status = Deleted`. `HasQueryFilter` excludes deleted records globally. The FK `ON DELETE RESTRICT` prevents hard-deletes of categories with products at the DB level.

### Domain Events

Domain events are raised only from **AggregateRoots** (not plain entities):

```csharp
// 1. Define in Domain/Entities/Events/
public sealed record ProductCreatedDomainEvent(Guid ProductId) : IDomainEvent;

// 2. Raise inside the aggregate (entity must inherit AggregateRoot)
public static Product Create(string name, decimal price, Guid categoryId)
{
    var product = new Product(Guid.NewGuid(), name, price, categoryId);
    product.RaiseDomainEvent(new ProductCreatedDomainEvent(product.Id));
    return product;
}

// 3. Handle in Application/Features/[Entity]/Events/
public sealed class ProductCreatedDomainEventHandler : IDomainEventHandler<ProductCreatedDomainEvent>
{
    public Task Handle(ProductCreatedDomainEvent e, CancellationToken ct) { ... }
}

// 4. Register in Infrastructure/DependencyInjection.cs
services.AddScoped<IDomainEventHandler<ProductCreatedDomainEvent>, ProductCreatedDomainEventHandler>();
```

### Adding a New Feature

1. **Domain** — entity inheriting `AggregateRoot` (or `Entity` if no events), factory method, repository interface, domain events in `Events/`.
2. **Infrastructure** — `IEntityTypeConfiguration<T>` (snake_case), repository impl, domain event handler registration, migration.
3. **Application** — `Features/[Entity]/` vertical slice: Commands + Queries + DTOs + Validators + Event handlers.
4. **API** — controller inheriting `ApiController` with `[ProducesResponseType]` on each action.
5. **Tests** — unit tests in `Store003Api.UnitTests`, integration tests in `Store003Api.IntegrationTests`.

---

## CI/CD — GitLab CI (`.gitlab-ci.yml`)

Three stages run on every push and merge request to `main`, `master`, or `develop`:

| Job | Stage | Description |
|---|---|---|
| `build` | build | `dotnet restore` + `dotnet build -c Release`. Artifacts shared with next stage. |
| `unit-tests` | test | Runs `Store003Api.UnitTests`. TRX results + coverage uploaded as artifacts. |
| `integration-tests` | test | Runs `Store003Api.IntegrationTests` with Docker-in-Docker (Testcontainers). |
| `docker-build` | docker | `docker build` validates the Dockerfile; push to GitLab Container Registry is opt-in. |

**Runner requirements:** `integration-tests` and `docker-build` need a runner with `privileged = true` (Docker-in-Docker). Testcontainers uses `TESTCONTAINERS_HOST_OVERRIDE=docker` and `DOCKER_HOST=tcp://docker:2375`.

---

## Database & Docker

### Connection String

| Environment | Value |
|---|---|
| Local (host) | `Host=localhost;Port=5432;Database=SSTemplateDb;Username=postgres;Password=postgres` |
| Docker Compose | `Host=db;Database=SSTemplateDb;Username=postgres;Password=postgres` |

### Database Schema

```
audit_entries   id, entity_name, action, timestamp, changed_by_id, changed_by, primary_key, old_values, new_values, affected_columns
categories      id, name, description, status, created_at, updated_at
products        id, name, price, category_id (FK→categories RESTRICT), status, created_at, updated_at
```

### Migrations

```bash
dotnet ef migrations add <Name> -p Store003Api.Infrastructure -s Store003Api.Api
dotnet ef database update  -p Store003Api.Infrastructure -s Store003Api.Api
```

Auto-migration runs on startup in `Development` via `context.Database.Migrate()`. Migration files: `Store003Api.Infrastructure/Migrations/`.

### Docker Compose Services

| Service | Port | Notes |
|---|---|---|
| `db` (postgres:15-alpine) | 5432 | Healthcheck; API waits `condition: service_healthy` |
| `keycloak` | 8081→8080 | API depends `condition: service_started` |
| `jaeger` (all-in-one:1.57) | 16686 (UI), 4317 (OTLP gRPC) | Receives traces from API; UI at `http://localhost:16686` |
| `api` | 8080 | All settings injected via env vars |

### Running

```bash
# Full stack
docker-compose up -d --build          # → http://localhost:8080/swagger

# Hot reload
docker-compose -f docker-compose.yml -f docker-compose.dev.yml up

# Local API + DB in Docker
docker-compose up -d db
dotnet run --project Store003Api.Api/Store003Api.Api.csproj
# → http://localhost:5273/swagger
```

### Configuration Files

| File | Purpose |
|---|---|
| `appsettings.json` | Base config — production-safe defaults (`RequireHttpsMetadata: true`) |
| `appsettings.Development.json` | Dev overrides — local DB, `RequireHttpsMetadata: false`, `AllowedOrigins: ["*"]` |
| `appsettings.Production.json` | Production template — replace all `REPLACE_WITH_*` placeholders before deploying |

### Key Environment Variables (Docker)

| Variable | Value |
|---|---|
| `ConnectionStrings__DefaultConnection` | `Host=db;Database=SSTemplateDb;Username=postgres;Password=postgres` |
| `JwtSettings__Authority` | `http://keycloak:8080/realms/SSTemplateRealm` |
| `JwtSettings__Audience` | `account` |
| `CorsSettings__AllowedOrigins__0` | `https://app.mydomain.com` |
| `Observability__ServiceName` | `Store003Api.Api` |
| `Observability__OtlpEndpoint` | `http://jaeger:4317` (or your collector URL) |
| `Observability__EnableConsoleExporter` | `false` |

---

## GitHub

- **Repo API:** https://github.com/jcochoa234/store-003-api
- **Repo Frontend:** https://github.com/jcochoa234/store-003-frontend
