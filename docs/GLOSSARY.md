# Glossary of Terms

Understanding the underlying concepts of this template is essential for efficient development. Refer to this glossary when in doubt.

---

## Architectural Concepts

* **Clean Architecture**: A software design philosophy that separates elements into layered rings. The overarching rule is that source code dependencies can only point inwards. Data access and UI are "plug-ins" to the core domain.

* **DDD (Domain-Driven Design)**: An approach that centers development around a rich domain model. Entities have private setters, factory methods for creation, and encapsulate their own invariants.

* **CQRS (Command Query Responsibility Segregation)**: A pattern that separates reading data (Queries) from writing/updating data (Commands). This clarifies intent and allows each side to scale independently.

* **Vertical Slice Architecture**: Features are organized by entity/use-case rather than by technical layer. Each slice (`Features/[Entity]/`) bundles its Commands, Queries, DTOs, and Validators together, maximizing cohesion.

---

## Custom Mediator (`Store003Api.Application.Mediator`)

A built-in, zero-dependency implementation of the Mediator pattern — the backbone of CQRS in this template. No external library required.

| Type | Role |
|---|---|
| `IRequest<TResponse>` | Marker interface for commands and queries |
| `IRequestHandler<TRequest, TResponse>` | Handles a specific request type |
| `IPipelineBehavior<TRequest, TResponse>` | Wraps handler execution (cross-cutting concerns) |
| `IMediator` | Entry point — `Send<TResponse>(request)` |
| `Unit` | Void return type for commands that produce no value |

Handlers are discovered via assembly scanning at startup in `DependencyInjection.cs`.

---

## Pipeline Behaviors

Executed in registration order around every request:

1. **`LoggingBehavior`** — Logs the request name, authenticated user, and elapsed execution time via Serilog.
2. **`ValidationBehavior`** — Runs all `IValidator<TRequest>` in parallel. If any fail, throws `ValidationException` → `ExceptionHandlingMiddleware` converts it to HTTP 400 with `ValidationProblemDetails`.

---

## Application Abstractions

* **`IDateTimeProvider`**: Abstracts system time. Exposes `UtcNow` (UTC) and `Now` (local time in America/Phoenix, UTC-7 fixed — Arizona does not observe DST). Injected into `AuditInterceptor` instead of calling `DateTime` directly, enabling deterministic unit testing.

* **`ICurrentUserService`**: Provides `UserId` and `UserName` of the authenticated user from the current HTTP context. Used by `AuditInterceptor` to stamp `ChangedBy` on every audit record.

* **`IDomainEventDispatcher`** / **`IDomainEventHandler<T>`**: After each `SaveChangesAsync`, `UnitOfWork` collects domain events raised by entities and dispatches them via `IDomainEventDispatcher`. Implement `IDomainEventHandler<TEvent>` to react to specific events.

---

## Technical Components

* **`AuditInterceptor`**: A scoped EF Core `SaveChangesInterceptor` that automatically sets `CreatedAt`/`UpdatedAt` via `IDateTimeProvider.Now` (America/Phoenix) and records full audit trails (entity name, action, old values, new values, `ChangedById`, `ChangedBy`) in the `audit_entries` table. The `ChangedById` stores the immutable JWT `sub` claim; `ChangedBy` stores the display name.

* **`Entity` (Primitives/Entity)**: Abstract base class providing identity (`Id`, `Status`, `CreatedAt`, `UpdatedAt`) and `SoftDelete()`. Does **not** carry domain events — use `AggregateRoot` when events are needed.

* **`AggregateRoot` (Primitives/AggregateRoot)**: Extends `Entity`. The root of a consistency boundary — the only type that can raise domain events via `RaiseDomainEvent()`. `Category` and `Product` are aggregate roots; `AuditEntry` is a plain `Entity`.

* **`ValueObject` (Primitives/ValueObject)**: Abstract base for immutable types defined entirely by their values (no identity, no `Id`). Equality is compared component-by-component. Use for domain concepts like `Money`, `Email`, or `Address`.

* **`Result<T>` / `ResultExtensions`**: All handlers return `Result<T>`. Use `result.Match(onSuccess, onFailure)` in controllers for clean railway-oriented flow — never use exceptions for expected business failures.

* **Fluent API Configuration**: EF Core mappings reside exclusively in `Infrastructure/Persistence/Configurations/`. One `IEntityTypeConfiguration<T>` per entity. All column names use `snake_case`.

* **`UnitOfWork`**: Wraps `SaveChangesAsync()` and dispatches domain events after persistence. Always use `IUnitOfWork.SaveChangesAsync()` from handlers — never call `context.SaveChangesAsync()` directly.

* **EF Core Retry Policy**: `EnableRetryOnFailure` is configured on the Npgsql provider (3 retries, 10 s max delay). Transient PostgreSQL failures (brief network blips, pod restarts) are retried automatically before surfacing as a 500 error.

* **`AsNoTracking`**: All read operations in `Repository<T>` (`GetByIdAsync`, `GetAllAsync`, `GetPagedAsync`) use `.AsNoTracking()`. This avoids EF Core tracking overhead for queries that only read data. Update handlers must use `DbContext.Set<T>().FindAsync(id)` (tracked) before modifying an entity.

---

## Project Flow Terms

* **Soft Delete**: Entities are never hard-deleted from the database. `SoftDelete()` sets `Status = StatusDataPolicy.Deleted`. A global `HasQueryFilter` in EF Core automatically excludes deleted records from all queries.

* **Data Seeding**: Sample data is populated via dedicated seeder classes in `Infrastructure/Persistence/Seeders/`. Never use `builder.HasData()` in Fluent API configurations — it clutters migration files.

* **`CorrelationIdMiddleware`**: Reads `X-Correlation-ID` from incoming requests or generates a new GUID if absent. Pushes it into the Serilog log context, echoes it in the response header, and includes it in `ProblemDetails` error responses under the `traceId` extension field. This lets clients reference a specific failed request when reporting issues.

* **OpenTelemetry**: Industry-standard observability framework. This template configures three signal types:
  - **Traces** — ASP.NET Core requests, HTTP client calls, and EF Core queries are automatically captured and exported via OTLP to Jaeger (local) or any compatible backend (Datadog, Azure Monitor, Grafana Tempo).
  - **Metrics** — Request counts, latencies, and HTTP client stats are exposed at `/metrics` in Prometheus format.
  - **Logs** — Serilog handles structured logs (separate from OTel intentionally, to preserve enrichment flexibility).
  - `ObservabilitySettings` controls the service name, OTLP endpoint, and whether console exporter is enabled.

* **`/metrics`**: Prometheus scraping endpoint generated automatically by `AddPrometheusExporter()`. Consumed by Prometheus + Grafana for dashboards and alerting. In production, restrict access to internal networks.

* **Jaeger**: An open-source distributed tracing backend included in `docker-compose.yml`. Access the UI at `http://localhost:16686` after running `docker-compose up`. Receives traces from the API via OTLP gRPC on port 4317.

* **`UseForwardedHeaders`**: Required when running behind a reverse proxy (nginx, Azure App Gateway, AWS ALB, Kubernetes ingress). Without it, the API sees the proxy's IP instead of the client's, HTTPS redirects can loop, and rate limiting partitions on the wrong key. Configured to trust all networks (safe for containerized environments).

* **`SecurityHeadersMiddleware`**: Adds security-related HTTP response headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`) and removes server fingerprinting headers (`Server`, `X-Powered-By`).

* **`ProblemDetails`** (RFC 7807): Standard format for HTTP error responses. Validation errors return `ValidationProblemDetails` with grouped errors per property. `OperationCanceledException` returns 499 silently. Unhandled exceptions return a generic `500 ProblemDetails`.

* **Options Pattern**: `JwtSettings` and `CorsSettings` are bound from `appsettings.json` via `IOptions<T>`. Every settings class has a corresponding `IValidateOptions<T>` validator registered with `.ValidateOnStart()` to catch misconfiguration at startup.

* **Health Checks (split probes)**:
  - `/health/live` — Liveness probe. No dependency checks. Always returns 200. Public (no auth). Used by Kubernetes to know if the process is alive.
  - `/health/ready` — Readiness probe. Checks PostgreSQL and Keycloak OIDC. Requires JWT authentication. Returns a JSON body with status per check. Used to know if the app can serve traffic.
