# Store003Api — Architecture Design

**Date:** 2026-04-24
**Status:** Approved
**Scope:** Full architecture reference for the Store003Api production-ready .NET 10 API template

---

## Table of Contents

1. [Overview](#1-overview)
2. [Architecture](#2-architecture)
3. [Layers](#3-layers)
   - [3.1 Domain](#31-domain-layer)
   - [3.2 Application](#32-application-layer)
   - [3.3 Infrastructure](#33-infrastructure-layer)
   - [3.4 API](#34-api-layer)
4. [Cross-Cutting Patterns](#4-cross-cutting-patterns)
   - [4.1 CQRS Pipeline](#41-cqrs-pipeline)
   - [4.2 Result Pattern](#42-result-pattern)
   - [4.3 Domain Events](#43-domain-events)
   - [4.4 Audit Trail](#44-audit-trail)
   - [4.5 Soft Delete](#45-soft-delete)
5. [Security & Auth](#5-security--auth)
6. [Observability](#6-observability)
7. [Operations](#7-operations)
- [Appendix A — Database Schema](#appendix-a--database-schema)
- [Appendix B — API Endpoints](#appendix-b--api-endpoints)
- [Appendix C — Full File Structure](#appendix-c--full-file-structure)
- [Appendix D — Environment Variables](#appendix-d--environment-variables)

---

## 1. Overview

### Purpose

Store003Api is a **production-ready .NET 10 Web API template** designed to be cloned and extended as the starting point for enterprise applications. It encodes opinionated but well-justified architectural decisions so teams can begin feature development without revisiting foundational concerns.

### Design Principles

| Principle | Application |
|-----------|-------------|
| **Clean Architecture** | Hard dependency boundaries; inner layers never reference outer layers |
| **Domain-Driven Design (DDD)** | Aggregates, factory methods, encapsulated state, domain events |
| **CQRS** | Commands (write) and queries (read) are strictly separated types and handlers |
| **Vertical Slice Architecture** | Features organized by entity/use-case, maximizing cohesion |
| **Result Pattern** | Business failures never throw — all handlers return `Result<T>` |
| **Railway-Oriented Programming** | Controllers use `Match` to map success/failure to HTTP responses |
| **Observability-First** | Structured logging, distributed tracing, and metrics built in from day one |
| **Zero MediatR** | Custom mediator implementation with no external CQRS library dependency |

### Tech Stack Summary

| Concern | Technology |
|---------|-----------|
| Runtime | .NET 10.0 / ASP.NET Core 10.0 |
| Database | PostgreSQL 15 via Npgsql + EF Core 10.0.5 |
| CQRS | Custom Mediator (in-house) |
| Validation | FluentValidation 12.1.1 |
| Auth | Keycloak 24.0.1 (OIDC) + JWT Bearer |
| Logging | Serilog 10.0.0 (file + console, structured) |
| Tracing | OpenTelemetry 1.15.x → OTLP → Jaeger |
| Metrics | OpenTelemetry → Prometheus (`/metrics`) |
| API Docs | Swashbuckle 7.2.0 (Swagger / OpenAPI) |
| Versioning | Asp.Versioning.Mvc 8.1.1 |
| Unit Tests | xUnit 2.9 + NSubstitute 5.3 + FluentAssertions 6.12 |
| Integration Tests | Testcontainers.PostgreSql 4.1 + WebApplicationFactory |
| Containers | Docker + Docker Compose |
| CI/CD | GitLab CI (`.gitlab-ci.yml`) |
| Formatting | CSharpier + EditorConfig |

### Quick Start

```bash
# Recommended: full stack via Docker
cd Store003Api
docker-compose up -d --build
# → http://localhost:8080/swagger

# Local development (hot reload)
docker-compose -f docker-compose.yml -f docker-compose.dev.yml up

# Run unit tests
dotnet test Store003Api.UnitTests/Store003Api.UnitTests.csproj

# Run integration tests
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj
```

---

## 2. Architecture

### Clean Architecture Layers

```mermaid
graph TD
    API["Store003Api.Api\n(Controllers, Middleware, DI Bootstrap)"]
    INF["Store003Api.Infrastructure\n(EF Core, Repositories, Services)"]
    APP["Store003Api.Application\n(CQRS, Mediator, Behaviors, Features)"]
    DOM["Store003Api.Domain\n(Entities, Primitives, Events, Interfaces)"]

    API --> INF
    API --> APP
    INF --> APP
    APP --> DOM
```

**Dependency Rule:** Arrows point inward only. `Domain` has zero external NuGet dependencies. Every outer layer may reference inner layers; no inner layer references an outer layer.

### Solution Projects

| Project | Role | Key Dependencies |
|---------|------|-----------------|
| `Store003Api.Domain` | Business core | None |
| `Store003Api.Application` | Use-case orchestration | Domain, FluentValidation |
| `Store003Api.Infrastructure` | Data & external services | Application, EF Core, Npgsql, Serilog, OpenTelemetry |
| `Store003Api.Api` | HTTP surface | Infrastructure, Application, Swashbuckle, Keycloak JWT |
| `Store003Api.UnitTests` | Fast, isolated tests | Domain, Application, NSubstitute, FluentAssertions |
| `Store003Api.IntegrationTests` | End-to-end API tests | Api, Testcontainers |

---

## 3. Layers

### 3.1 Domain Layer

The innermost layer. Contains all business logic, rules, and types. **Zero external NuGet dependencies.**

#### Primitives

**`Entity`** — Base class for all domain objects with identity.
```csharp
public abstract class Entity
{
    public Guid Id { get; protected set; }
    protected Entity() { Id = Guid.NewGuid(); }
}
```

**`AggregateRoot`** — Extends `Entity`. The only type allowed to raise domain events.
```csharp
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
}
```

**`ValueObject`** — Immutable, equality by value (not by reference/id).
```csharp
public abstract class ValueObject
{
    protected abstract IEnumerable<object> GetEqualityComponents();
    public override bool Equals(object? obj) { /* structural equality */ }
    public override int GetHashCode() { /* hash from components */ }
}
```

**`Result<T>`** — Discriminated union for operation outcomes. Replaces exceptions for business failures.
```csharp
public class Result<T>
{
    public T? Value { get; }
    public Error Error { get; }
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    public static Result<T> Success(T value) => new(value, Error.None, true);
    public static Result<T> Failure(Error error) => new(default, error, false);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<Error, TResult> onFailure)
        => IsSuccess ? onSuccess(Value!) : onFailure(Error);
}
```

**`Error`** — Describes a business failure with a code and message.
```csharp
public record Error(string Code, string Message)
{
    public static readonly Error None = new(string.Empty, string.Empty);
    public static readonly Error NullValue = new("Error.NullValue", "Null value was provided");
}
```

**`IDomainEvent`** — Marker interface for domain events.
```csharp
public interface IDomainEvent { }
```

**`PagedResponse<T>`** — Generic pagination wrapper returned by all list queries.
```csharp
public class PagedResponse<T>
{
    public IEnumerable<T> Items { get; }
    public int TotalCount { get; }
    public int Page { get; }
    public int PageSize { get; }
    public int TotalPages { get; }
}
```

#### Entities

**`Category`** — Aggregate root. Owns a collection of products logically.
- Properties: `Id`, `Name`, `Description`, `Status`, `CreatedAt`, `UpdatedAt`
- Factory: `Category.Create(name, description)` — enforces invariants, sets initial status
- Methods: `Update(name, description)`, `SoftDelete()`
- Status: `Active`, `Inactive`, `Deleted` (enum)

**`Product`** — Aggregate root. References a `Category` by foreign key.
- Properties: `Id`, `Name`, `Price`, `CategoryId`, `Status`, `CreatedAt`, `UpdatedAt`
- Factory: `Product.Create(name, price, categoryId)` — raises `ProductCreatedDomainEvent`
- Methods: `Update(name, price, categoryId)`, `SoftDelete()`

**`AuditEntry`** — Entity (not aggregate root). Written by `AuditInterceptor`, never by application code.
- Properties: `Id`, `EntityName`, `Action`, `Timestamp`, `ChangedById`, `ChangedBy`, `PrimaryKey`, `OldValues` (JSONB), `NewValues` (JSONB), `AffectedColumns` (JSONB)

#### Domain Events

**`ProductCreatedDomainEvent`** — Raised inside `Product.Create()`.
```csharp
public record ProductCreatedDomainEvent(Guid ProductId) : IDomainEvent;
```

#### Repository Interfaces

Defined in Domain so Application can depend on them without knowing the implementation.
```csharp
public interface IRepository<T> where T : Entity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<T>> GetAllAsync(CancellationToken ct = default);
    void Add(T entity);
    void Update(T entity);
    void Remove(T entity);
}

public interface ICategoryRepository : IRepository<Category>
{
    Task<PagedResponse<Category>> GetPagedAsync(/* filters */);
}

public interface IProductRepository : IRepository<Product>
{
    Task<PagedResponse<Product>> GetPagedAsync(/* filters */);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
```

---

### 3.2 Application Layer

Orchestrates use cases. Contains the custom mediator, pipeline behaviors, abstractions, and vertical slices.

#### Custom Mediator

Built from scratch — no MediatR dependency. Provides the same dispatching contract.

```csharp
// Core types
public interface IRequest<TResponse> { }
public interface IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct);
}

// Pipeline behavior (middleware)
public interface IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct);
}

// Dispatcher
public interface IMediator
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default);
}

// Void return value for commands that return no data
public sealed class Unit
{
    public static readonly Unit Value = new();
}
```

The `Mediator` implementation:
1. Resolves `IRequestHandler<TRequest, TResponse>` from DI using a cached generic wrapper
2. Wraps the handler in registered `IPipelineBehavior<TRequest, TResponse>` instances (in registration order)
3. Executes the pipeline and returns the response

#### Pipeline Behaviors

Behaviors execute in **registration order** (first registered = outermost wrapper).

**`LoggingBehavior<TRequest, TResponse>`** — Logs request name, execution time, and result.
- Logs `Information` on start: `"Handling {RequestName}"`
- Logs `Information` on success: `"Handled {RequestName} in {ElapsedMs}ms"`
- Logs `Warning` on failure result: `"Request {RequestName} failed with error {ErrorCode}"`
- Does NOT catch exceptions (let `ExceptionHandlingMiddleware` handle those)

**`ValidationBehavior<TRequest, TResponse>`** — Runs FluentValidation before the handler.
- Resolves all `IValidator<TRequest>` from DI and runs them in parallel
- If no validators registered → passes through immediately
- If validators fail → throws `ValidationException` (caught by `ExceptionHandlingMiddleware` → HTTP 400 `ValidationProblemDetails`, errors grouped by property)
- Does NOT return `Result.Failure` — validation is treated as a cross-cutting concern, not a business failure

Registration order: `LoggingBehavior` → `ValidationBehavior` → `Handler`

#### Abstractions

Application-layer interfaces implemented in Infrastructure:

```csharp
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }  // UTC — used for DB timestamps
    DateTime Now { get; }     // Local time (America/Phoenix, UTC-7 fixed, no DST)
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? UserName { get; }
}

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct);
}
```

#### Features — Vertical Slices

Each feature is a self-contained folder under `Features/{EntityName}/`:

```
Features/
├── Products/
│   ├── Commands/
│   │   ├── CreateProduct/
│   │   │   ├── CreateProductCommand.cs       (IRequest<Result<Guid>>)
│   │   │   ├── CreateProductCommandHandler.cs
│   │   │   └── CreateProductCommandValidator.cs
│   │   ├── UpdateProduct/
│   │   └── DeleteProduct/
│   ├── Queries/
│   │   ├── GetProducts/
│   │   │   ├── GetProductsQuery.cs           (IRequest<Result<PagedResponse<ProductDto>>>)
│   │   │   ├── GetProductsQueryHandler.cs
│   │   │   └── ProductDto.cs
│   │   └── GetProductById/
│   └── Events/
│       └── ProductCreatedDomainEventHandler.cs
└── Categories/
    ├── Commands/
    ├── Queries/
    └── (no Events folder — no domain events for Category yet)
```

**Command conventions:**
- Return `Result<Guid>` (new entity id) for creates
- Return `Result<Unit>` for updates/deletes (`Unit` is the void return value type)
- Always have a paired `*Validator` class
- Never query the DB — delegate reads to Infrastructure after write

**Query conventions:**
- Return `Result<T>` or `Result<PagedResponse<T>>`
- Use `AsNoTracking()` via repository
- DTOs are defined alongside the query, not in Domain

---

### 3.3 Infrastructure Layer

Implements Application interfaces. Contains all I/O concerns: database, external services, interceptors, seeders.

#### ApplicationDbContext

```csharp
public class ApplicationDbContext : DbContext
{
    public DbSet<Category> Categories { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<AuditEntry> AuditEntries { get; set; }
}
```

- Registered with **retry on failure**: 3 retries, 10-second exponential backoff
- In `Development`: migrations auto-applied at startup
- Uses **Fluent API only** — no Data Annotations on entities
- All table/column names are `snake_case`
- `AuditInterceptor` registered as a `SaveChangesInterceptor`

#### Entity Configurations (Fluent API)

Each entity has a dedicated `IEntityTypeConfiguration<T>` class:

```csharp
// CategoryConfiguration example
builder.ToTable("categories");
builder.HasKey(c => c.Id);
builder.Property(c => c.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
builder.HasQueryFilter(c => c.Status != StatusDataPolicy.Deleted); // global soft-delete filter
```

**Rules:**
- All columns `snake_case`
- All string properties have explicit `HasMaxLength`
- Soft-delete global filter on every entity with `Status`
- No `builder.HasData()` — use seeders instead

#### Repositories

`GenericRepository<T>` implements `IRepository<T>`. Specific repositories (`CategoryRepository`, `ProductRepository`) extend it and implement entity-specific interfaces.

```csharp
public class GenericRepository<T> : IRepository<T> where T : Entity
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _dbSet.FindAsync([id], ct);

    public void Add(T entity) => _dbSet.Add(entity);
    // ...
}
```

Paged queries build `IQueryable<T>` with dynamic filtering, sorting, and `Skip`/`Take` before materializing.

#### AuditInterceptor

`SaveChangesInterceptor` that captures entity changes **before** saving, then writes `AuditEntry` records **within the same transaction**.

```
Tracked entries with state Added/Modified/Deleted
    → Capture OldValues (from OriginalValues)
    → Capture NewValues (from CurrentValues)
    → Capture AffectedColumns (changed property names)
    → Resolve ChangedById / ChangedBy from ICurrentUserService
    → Create AuditEntry records
    → Append to DbContext (same SaveChanges call)
```

#### Services

| Class | Interface | Responsibility |
|-------|-----------|---------------|
| `DateTimeProvider` | `IDateTimeProvider` | Returns `DateTime.UtcNow` |
| `CurrentUserService` | `ICurrentUserService` | Reads `IHttpContextAccessor` → JWT claims (`sub`, `preferred_username`) |
| `DomainEventDispatcher` | `IDomainEventDispatcher` | Resolves `IDomainEventHandler<T>` from DI, invokes each sequentially |

#### Data Seeders

Seeders implement a common interface and are invoked at startup (Development only):

```csharp
public interface IDataSeeder
{
    Task SeedAsync(CancellationToken ct);
}

// Seeders check for existing data before inserting
public class CategorySeeder : IDataSeeder
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if (await _context.Categories.AnyAsync(ct)) return;
        // seed initial categories
    }
}
```

---

### 3.4 API Layer

The outermost layer. Bootstraps the application, exposes HTTP endpoints, and applies middleware.

#### ApiController Base

All controllers inherit from `ApiController`:

```csharp
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public abstract class ApiController : ControllerBase
{
    protected IActionResult HandleFailure(Error error) => error.ErrorType switch
    {
        ErrorType.NotFound => NotFound(CreateProblemDetails(error)),
        ErrorType.Conflict => Conflict(CreateProblemDetails(error)),
        _                  => BadRequest(CreateProblemDetails(error))
    };
}
```

Controllers inject `IMediator` and dispatch commands/queries. Responses use `result.Match(Ok, HandleFailure)`.

#### Endpoints

**`ProductsController`** (`/api/v1/products`):
- `GET /` — `GetProductsQuery` (query params: `page`, `pageSize`, `search`, `sortField`, `sortOrder`, `status`, `categoryId`, `minPrice`, `maxPrice`)
- `GET /{id}` — `GetProductByIdQuery`
- `POST /` — `CreateProductCommand`
- `PUT /{id}` — `UpdateProductCommand`
- `DELETE /{id}` — `DeleteProductCommand`

**`CategoriesController`** (`/api/v1/categories`):
- `GET /` — `GetAllCategoriesQuery` (query params: `page`, `pageSize`, `search`, `sortField`, `sortOrder`, `status`)
- `POST /` — `CreateCategoryCommand`
- `PUT /{id}` — `UpdateCategoryCommand`
- `DELETE /{id}` — `DeleteCategoryCommand`

#### Middleware Pipeline (Program.cs order)

```
ForwardedHeaders → SecurityHeadersMiddleware → CorrelationIdMiddleware
→ ResponseCompression (Brotli + Gzip) → SerilogRequestLogging → HttpsRedirection
→ CORS → RateLimiter (100 req/min) → ExceptionHandlingMiddleware
→ Authentication → Authorization
→ /health/live (public) → /health/ready (auth) → Controllers
```

#### Authorization Policies

Three tiers based on Keycloak realm roles:

| Policy | Required Role(s) | Applied To |
|--------|-----------------|-----------|
| `It` | `it` | DELETE endpoints only |
| `Supervisor` | `it` OR `supervisor` | POST, PUT endpoints |
| `Standard` | `it` OR `supervisor` OR `standard` | Reference only (all authenticated) |

```csharp
// Registration in Program.cs
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("It", policy =>
        policy.RequireRole("it"));
    options.AddPolicy("Supervisor", policy =>
        policy.RequireRole("it", "supervisor"));
    options.AddPolicy("Standard", policy =>
        policy.RequireRole("it", "supervisor", "standard"));
});
```

#### Configuration (Options Pattern)

All config sections are strongly typed with startup validation:

```csharp
public class JwtSettings
{
    public string Authority { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
}

// Validated at startup — application fails fast on misconfiguration
builder.Services.AddOptions<JwtSettings>()
    .BindConfiguration("Jwt")
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

---

## 4. Cross-Cutting Patterns

### 4.1 CQRS Pipeline

Full request flow for a **Command** (write operation):

```mermaid
sequenceDiagram
    participant C as Controller
    participant M as Mediator
    participant LB as LoggingBehavior
    participant VB as ValidationBehavior
    participant V as Validator
    participant H as Handler
    participant R as Repository
    participant UoW as UnitOfWork
    participant AI as AuditInterceptor
    participant DB as PostgreSQL
    participant DED as DomainEventDispatcher
    participant EH as EventHandler

    C->>M: Send(CreateProductCommand)
    M->>LB: Handle(request, next)
    LB->>VB: next()
    VB->>V: ValidateAsync(command)
    V-->>VB: ValidationResult
    alt Validation fails
        VB-->>C: Result.Failure(validationError)
    else Validation passes
        VB->>H: next()
        H->>R: Add(product)
        H->>UoW: SaveChangesAsync()
        UoW->>AI: (interceptor fires)
        AI->>DB: INSERT product + INSERT audit_entry
        DB-->>H: 
        H->>DED: DispatchAsync(domainEvents)
        DED->>EH: Handle(ProductCreatedDomainEvent)
        H-->>C: Result.Success(productId)
    end
```

Full request flow for a **Query** (read operation):

```mermaid
sequenceDiagram
    participant C as Controller
    participant M as Mediator
    participant LB as LoggingBehavior
    participant H as QueryHandler
    participant R as Repository
    participant DB as PostgreSQL

    C->>M: Send(GetProductsQuery)
    M->>LB: Handle(request, next)
    Note over LB: No ValidationBehavior for queries (no validator registered)
    LB->>H: next()
    H->>R: GetPagedAsync(filters)
    R->>DB: SELECT (AsNoTracking, filtered, sorted, paginated)
    DB-->>R: rows
    R-->>H: PagedResponse<Product>
    H-->>C: Result.Success(PagedResponse<ProductDto>)
```

### 4.2 Result Pattern

All handlers return `Result<T>` — never throw for business failures.

```csharp
// In handler
public async Task<Result<Guid>> Handle(CreateProductCommand cmd, CancellationToken ct)
{
    var category = await _categoryRepository.GetByIdAsync(cmd.CategoryId, ct);
    if (category is null)
        return Result<Guid>.Failure(ProductErrors.CategoryNotFound(cmd.CategoryId));

    var product = Product.Create(cmd.Name, cmd.Price, cmd.CategoryId);
    _productRepository.Add(product);
    await _unitOfWork.SaveChangesAsync(ct);
    return Result<Guid>.Success(product.Id);
}

// In controller
var result = await _mediator.Send(command, ct);
return result.Match(
    id => CreatedAtAction(nameof(GetById), new { id }, id),
    HandleFailure
);
```

**Error naming convention:** `{Entity}Errors.{FailureReason}(params)` static factory methods on a static class per entity.

### 4.3 Domain Events

Domain events decouple side effects from the primary business operation.

**Flow:**
1. Aggregate root raises event inside factory/method: `RaiseDomainEvent(new ProductCreatedDomainEvent(Id))`
2. Handler calls `_unitOfWork.SaveChangesAsync()` — the `UnitOfWork` implementation:
   - Collects domain events from all tracked aggregate roots
   - Calls `base.SaveChangesAsync()` (persists changes to DB)
   - Clears events from all aggregates
   - Calls `_domainEventDispatcher.DispatchAsync(events)`
3. `DomainEventDispatcher` resolves `IDomainEventHandler<TEvent>` implementations from DI and invokes each

**Handler registration:**
```csharp
// In Application DI
services.AddScoped<IDomainEventHandler<ProductCreatedDomainEvent>,
                   ProductCreatedDomainEventHandler>();
```

**Current handlers:**
- `ProductCreatedDomainEventHandler` — logs the event (placeholder for real side effects like sending emails, updating read models, etc.)

### 4.4 Audit Trail

The `AuditInterceptor` captures every database change without any application-layer coupling.

```
Entity state → AuditEntry Action
Added        → "Created"
Modified     → "Updated"
Deleted      → "Deleted"
```

**Captured data:**
- `EntityName`: CLR type name of the changed entity
- `Action`: Created / Updated / Deleted
- `PrimaryKey`: Stringified PK value
- `OldValues`: JSONB snapshot of original values (null for Created)
- `NewValues`: JSONB snapshot of current values (null for hard Deleted)
- `AffectedColumns`: JSONB array of changed property names
- `ChangedById` / `ChangedBy`: from JWT claims via `ICurrentUserService`
- `Timestamp`: `IDateTimeProvider.UtcNow`

The audit entry is written in the **same transaction** as the business change — atomicity is guaranteed.

### 4.5 Soft Delete

Entities are never hard-deleted from the database.

```csharp
public enum StatusDataPolicy { Active = 1, Inactive = 2, Deleted = 3 }

// In entity
public void SoftDelete() => Status = Status.Deleted;

// In EF configuration — automatically excludes deleted records from all queries
builder.HasQueryFilter(e => e.Status != StatusDataPolicy.Deleted);
```

To include deleted records (e.g., for audit queries): `dbSet.IgnoreQueryFilters()`.

---

## 5. Security & Auth

### Keycloak OIDC

Keycloak runs as a Docker service. The template ships with a pre-configured realm (`ss-realm`) containing:
- Client: `ss-api` (Bearer-only)
- Roles: `it`, `supervisor`, `standard`
- Test users with role assignments

Token endpoint: `http://localhost:8081/realms/SSTemplateRealm/protocol/openid-connect/token`

### JWT Bearer Configuration

```json
// appsettings.json
"JwtSettings": {
  "Authority": "http://localhost:8081/realms/SSTemplateRealm",
  "Audience": "account",
  "RequireHttpsMetadata": false
}
```

ASP.NET Core validates:
- Token signature (via Keycloak JWKS endpoint)
- Audience claim
- Expiration
- Issuer

### Authorization Flow

```
Request → JWT validated → Claims extracted → Policy evaluated → Controller action
```

Role claims are extracted from the JWT `realm_access.roles` array (Keycloak format). The JWT configuration maps these to standard `ClaimTypes.Role` via a claims transformer.

### Security Headers (SecurityHeadersMiddleware)

Applied to every response:
- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `X-XSS-Protection: 1; mode=block`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Content-Security-Policy: default-src 'self'`

---

## 6. Observability

### Structured Logging (Serilog)

All logs are structured (key-value pairs, not interpolated strings).

```csharp
// Correct
_logger.LogInformation("Handling {RequestName} for user {UserId}", requestName, userId);

// Wrong — loses structure
_logger.LogInformation($"Handling {requestName} for user {userId}");
```

Sinks configured: **Console** (development) + **File** (`logs/log-.txt`, rolling daily).

The `CorrelationIdMiddleware` enriches every log entry with `CorrelationId` from the `X-Correlation-ID` header (generated if absent). This links all log entries for a single HTTP request.

### OpenTelemetry

Three pillars configured separately:

**Traces** — via OTLP exporter:
- `AddAspNetCoreInstrumentation` — HTTP requests (incoming)
- `AddHttpClientInstrumentation` — HTTP clients (outgoing, e.g., Keycloak calls)
- `AddEntityFrameworkCoreInstrumentation` — EF Core queries
- Exported to Jaeger at `http://jaeger:4317` (configurable via `OTEL_EXPORTER_OTLP_ENDPOINT`)

**Metrics** — via Prometheus exporter:
- `AddAspNetCoreInstrumentation` — request counts, durations, error rates
- `AddRuntimeInstrumentation` — GC, thread pool, allocations
- Exposed at `GET /metrics` (Prometheus scrape endpoint)

**Logs** — via Serilog (separate from OTLP logs pipeline, preserves enrichment context).

### Jaeger UI

Available at `http://localhost:16686` when running via Docker Compose. Search traces by service name `ss-template`.

---

## 7. Operations

### Docker Compose Stack

```yaml
services:
  db:        # PostgreSQL 15-alpine, port 5432 — healthcheck; API waits service_healthy
  keycloak:  # Keycloak 24.0.1, host port 8081 → container 8080
  jaeger:    # Jaeger 1.57, ports 16686 (UI), 4317 (OTLP gRPC)
  api:       # Store003Api API, port 8080
```

All services share a Docker network. The API waits for `db` and `keycloak` to be healthy before starting.

Hot-reload override (`docker-compose.dev.yml`) mounts the source directory into the container and runs `dotnet watch`.

### Database Migrations

```bash
# Add a new migration
dotnet ef migrations add <MigrationName> \
  -p Store003Api.Infrastructure/Store003Api.Infrastructure.csproj \
  -s Store003Api.Api/Store003Api.Api.csproj

# Apply manually
dotnet ef database update \
  -p Store003Api.Infrastructure/Store003Api.Infrastructure.csproj \
  -s Store003Api.Api/Store003Api.Api.csproj
```

In `Development`, migrations auto-apply at startup. In `Production`, they must be applied manually (deployment checklist item).

### GitLab CI/CD

Three stages defined in `.gitlab-ci.yml`:

| Stage | Jobs | Trigger |
|-------|------|---------|
| `build` | `dotnet build` | Every push |
| `test` | `dotnet test` (unit + integration) | Every push |
| `docker` | `docker build` + push to registry | Tags / main branch |

The integration test job spins up a PostgreSQL service container via Testcontainers (not a GitLab service).

### Testing Strategy

**Unit Tests** (`Store003Api.UnitTests`):
- Test domain entities: factory methods, state transitions, invariants
- Test application handlers: mock `IRepository`, `IUnitOfWork`, `ICurrentUserService`
- Test validators: valid and invalid inputs
- Tools: xUnit, NSubstitute (mocking), FluentAssertions

```csharp
// Example: handler test
var handler = new CreateProductCommandHandler(
    _productRepository,  // NSubstitute mock
    _unitOfWork,         // NSubstitute mock
    _dateTimeProvider);

var result = await handler.Handle(validCommand, CancellationToken.None);

result.IsSuccess.Should().BeTrue();
_productRepository.Received(1).Add(Arg.Any<Product>());
await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
```

**Integration Tests** (`Store003Api.IntegrationTests`):
- Spin up a real PostgreSQL container via Testcontainers
- Use `WebApplicationFactory` to host the full API in-process
- Test full HTTP request → DB round trips
- No mocks for infrastructure — test real behavior

```csharp
public class ProductsApiTests : IClassFixture<IntegrationTestFactory>
{
    // IntegrationTestFactory replaces PostgreSQL connection string
    // with Testcontainers instance
    private readonly HttpClient _client;

    [Fact]
    public async Task CreateProduct_Returns201_WhenValid()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/products", validCommand);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
```

**Coverage matrix:**

| Scenario | Unit | Integration |
|----------|------|-------------|
| Entity factory invariants | ✓ | — |
| Domain events raised | ✓ | — |
| Handler success path | ✓ | ✓ |
| Handler failure path | ✓ | ✓ |
| Validation errors | ✓ | ✓ |
| Auth enforcement | — | ✓ |
| Soft delete filter | — | ✓ |
| Audit entries created | — | ✓ |

---

## Appendix A — Database Schema

```sql
CREATE TABLE categories (
    id          UUID            PRIMARY KEY,
    name        VARCHAR(150)    NOT NULL,
    description VARCHAR(500),
    status      INTEGER         NOT NULL DEFAULT 1,
    created_at  TIMESTAMPTZ     NOT NULL,
    updated_at  TIMESTAMPTZ     NOT NULL
);

CREATE TABLE products (
    id          UUID            PRIMARY KEY,
    name        VARCHAR(150)    NOT NULL,
    price       DECIMAL(18,2)   NOT NULL,
    category_id UUID            NOT NULL REFERENCES categories(id) ON DELETE RESTRICT,
    status      INTEGER         NOT NULL DEFAULT 1,
    created_at  TIMESTAMPTZ     NOT NULL,
    updated_at  TIMESTAMPTZ     NOT NULL
);

CREATE TABLE audit_entries (
    id               UUID         PRIMARY KEY,
    entity_name      VARCHAR      NOT NULL,
    action           VARCHAR      NOT NULL,
    timestamp        TIMESTAMPTZ  NOT NULL,
    changed_by_id    UUID,
    changed_by       VARCHAR,
    primary_key      VARCHAR      NOT NULL,
    old_values       JSONB,
    new_values       JSONB,
    affected_columns JSONB
);
```

**Status enum mapping:** `Active = 1`, `Inactive = 2`, `Deleted = 3`

---

## Appendix B — API Endpoints

### Products (`/api/v1/products`)

| Method | Path | Command/Query | Auth Policy | Description |
|--------|------|--------------|-------------|-------------|
| `GET` | `/` | `GetProductsQuery` | `[Authorize]` | Paginated list with filters |
| `GET` | `/{id}` | `GetProductByIdQuery` | `[Authorize]` | Single product by ID |
| `POST` | `/` | `CreateProductCommand` | `Supervisor` | Create new product |
| `PUT` | `/{id}` | `UpdateProductCommand` | `Supervisor` | Update existing product |
| `DELETE` | `/{id}` | `DeleteProductCommand` | `It` | Soft-delete product |

**GET `/` query parameters:** `page` (int), `pageSize` (int), `search` (string), `sortField` (string), `sortOrder` (`asc`/`desc`), `status` (int), `categoryId` (Guid), `minPrice` (decimal), `maxPrice` (decimal)

### Categories (`/api/v1/categories`)

| Method | Path | Command/Query | Auth Policy | Description |
|--------|------|--------------|-------------|-------------|
| `GET` | `/` | `GetAllCategoriesQuery` | `[Authorize]` | Paginated list with filters |
| `POST` | `/` | `CreateCategoryCommand` | `Supervisor` | Create new category |
| `PUT` | `/{id}` | `UpdateCategoryCommand` | `Supervisor` | Update existing category |
| `DELETE` | `/{id}` | `DeleteCategoryCommand` | `It` | Soft-delete category |

**GET `/` query parameters:** `page` (int), `pageSize` (int), `search` (string), `sortField` (string), `sortOrder` (`asc`/`desc`), `status` (int)

### Health & Observability

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `GET` | `/health/live` | None | Liveness probe (always 200) |
| `GET` | `/health/ready` | JWT | Readiness (checks PostgreSQL + Keycloak) |
| `GET` | `/metrics` | None | Prometheus metrics scrape endpoint |

---

## Appendix C — Full File Structure

```
Store003Api/
├── Store003Api.Domain/
│   ├── Primitives/
│   │   ├── Entity.cs
│   │   ├── AggregateRoot.cs
│   │   ├── ValueObject.cs
│   │   ├── Result.cs
│   │   ├── Error.cs
│   │   ├── IDomainEvent.cs
│   │   └── PagedResponse.cs
│   ├── Entities/
│   │   ├── Category.cs
│   │   ├── Product.cs
│   │   └── AuditEntry.cs
│   ├── Events/
│   │   └── ProductCreatedDomainEvent.cs
│   ├── Enums/
│   │   └── Status.cs
│   └── Repositories/
│       ├── IRepository.cs
│       ├── ICategoryRepository.cs
│       ├── IProductRepository.cs
│       └── IUnitOfWork.cs
│
├── Store003Api.Application/
│   ├── Mediator/
│   │   ├── IRequest.cs
│   │   ├── IRequestHandler.cs
│   │   ├── IPipelineBehavior.cs
│   │   ├── IMediator.cs
│   │   ├── Mediator.cs
│   │   └── RequestHandlerDelegate.cs
│   ├── Abstractions/
│   │   ├── IDateTimeProvider.cs
│   │   ├── ICurrentUserService.cs
│   │   ├── IDomainEventDispatcher.cs
│   │   └── IDomainEventHandler.cs
│   ├── Behaviors/
│   │   ├── LoggingBehavior.cs
│   │   └── ValidationBehavior.cs
│   ├── Exceptions/
│   │   └── ValidationException.cs
│   ├── Features/
│   │   ├── Products/
│   │   │   ├── Commands/
│   │   │   │   ├── CreateProduct/
│   │   │   │   │   ├── CreateProductCommand.cs
│   │   │   │   │   ├── CreateProductCommandHandler.cs
│   │   │   │   │   └── CreateProductCommandValidator.cs
│   │   │   │   ├── UpdateProduct/
│   │   │   │   └── DeleteProduct/
│   │   │   ├── Queries/
│   │   │   │   ├── GetProducts/
│   │   │   │   │   ├── GetProductsQuery.cs
│   │   │   │   │   ├── GetProductsQueryHandler.cs
│   │   │   │   │   └── ProductDto.cs
│   │   │   │   └── GetProductById/
│   │   │   └── Events/
│   │   │       └── ProductCreatedDomainEventHandler.cs
│   │   └── Categories/
│   │       ├── Commands/
│   │       └── Queries/
│   └── DependencyInjection.cs
│
├── Store003Api.Infrastructure/
│   ├── Persistence/
│   │   ├── ApplicationDbContext.cs
│   │   ├── Configurations/
│   │   │   ├── CategoryConfiguration.cs
│   │   │   ├── ProductConfiguration.cs
│   │   │   └── AuditEntryConfiguration.cs
│   │   ├── Interceptors/
│   │   │   └── AuditInterceptor.cs
│   │   ├── Repositories/
│   │   │   ├── GenericRepository.cs
│   │   │   ├── CategoryRepository.cs
│   │   │   └── ProductRepository.cs
│   │   ├── UnitOfWork.cs
│   │   └── Seeders/
│   │       ├── IDataSeeder.cs
│   │       ├── CategorySeeder.cs
│   │       └── ProductSeeder.cs
│   ├── Services/
│   │   ├── DateTimeProvider.cs
│   │   ├── CurrentUserService.cs
│   │   └── DomainEventDispatcher.cs
│   └── DependencyInjection.cs
│
├── Store003Api.Api/
│   ├── Authorization/
│   │   └── Policies.cs
│   ├── Controllers/
│   │   ├── ApiController.cs
│   │   ├── ProductsController.cs
│   │   └── CategoriesController.cs
│   ├── Middleware/
│   │   ├── SecurityHeadersMiddleware.cs
│   │   ├── CorrelationIdMiddleware.cs
│   │   └── ExceptionHandlingMiddleware.cs
│   ├── Settings/
│   │   ├── JwtSettings.cs
│   │   └── CorsSettings.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── appsettings.Production.json
│   └── Program.cs
│
├── Store003Api.UnitTests/
│   ├── Domain/
│   │   ├── CategoryTests.cs
│   │   └── ProductTests.cs
│   └── Application/
│       ├── Products/
│       │   ├── CreateProductCommandHandlerTests.cs
│       │   └── CreateProductCommandValidatorTests.cs
│       └── Categories/
│
├── Store003Api.IntegrationTests/
│   ├── Infrastructure/
│   │   ├── IntegrationTestFactory.cs
│   │   └── BaseIntegrationTest.cs
│   └── Api/
│       └── Products/
│           └── ProductsApiTests.cs
│
├── docs/
│   ├── SETUP.md
│   ├── PROJECT_RULES.md
│   ├── GLOSSARY.md
│   ├── ARCHITECTURE_DIAGRAM.md
│   ├── ARCHITECTURE_STRUCTURE.md
│   └── superpowers/
│       └── specs/
│           └── 2026-04-24-ss-template-architecture-design.md  ← this file
│
├── Store003Api.slnx
├── README.md
├── CLAUDE.md
├── Dockerfile
├── docker-compose.yml
├── docker-compose.dev.yml
├── .gitlab-ci.yml
├── .env.example
├── .editorconfig
└── .csharpierrc
```

---

## Appendix D — Environment Variables

| Variable | Default | Description |
|----------|---------|-------------|
| `ConnectionStrings__DefaultConnection` | `Host=db;Database=SSTemplateDb;Username=postgres;Password=postgres` | PostgreSQL connection string |
| `JwtSettings__Authority` | `http://keycloak:8080/realms/SSTemplateRealm` | Keycloak realm URL (internal Docker network) |
| `JwtSettings__Audience` | `account` | Expected JWT audience |
| `CorsSettings__AllowedOrigins__0` | `https://app.mydomain.com` | CORS whitelist (production) |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | `http://jaeger:4317` | OpenTelemetry OTLP endpoint |
| `OTEL_SERVICE_NAME` | `ss-template` | Service name in traces |
| `Serilog__MinimumLevel__Default` | `Information` | Minimum log level |
| `ASPNETCORE_ENVIRONMENT` | `Development` | Runtime environment |
| `KEYCLOAK_ADMIN` | `admin` | Keycloak admin user (Docker only) |
| `KEYCLOAK_ADMIN_PASSWORD` | `admin` | Keycloak admin password (Docker only) |

> **Production note:** Replace all default credentials before deployment. See `SETUP.md` production deployment checklist.
