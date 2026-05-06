# Store003Api API

An enterprise-ready **.NET 10 API Template** designed for scalability and maintainability, adhering to **Clean Architecture**, **Domain-Driven Design (DDD)**, and **CQRS** principles.

---

## Core Features

* **CQRS** — Implemented via a **custom built-in Mediator** (zero external dependencies). Commands and Queries are strictly separated and dispatched through a typed pipeline.
* **Pipeline Behaviors** — Every request passes through a `LoggingBehavior` (timing + user) and a `ValidationBehavior` (FluentValidation) before reaching its handler.
* **Clean Architecture** — Hard dependency boundaries across Domain, Application, Infrastructure, and API layers.
* **Domain Primitives** — `Entity`, `AggregateRoot`, and `ValueObject` base classes for clean DDD modeling.
* **Domain Events** — Only aggregate roots raise typed events; `UnitOfWork` dispatches them after each successful save.
* **Audit Trail** — `AuditInterceptor` automatically tracks `CreatedAt`, `UpdatedAt`, `ChangedById`, `ChangedBy`, and full old/new value diffs.
* **Result Pattern** — All handlers return `Result<T>`. Controllers use `result.Match(onSuccess, onFailure)` — no exception-driven control flow for business rules.
* **Security Headers** — `SecurityHeadersMiddleware` adds OWASP-recommended headers and removes server fingerprinting on every response.
* **Correlation ID** — `CorrelationIdMiddleware` propagates `X-Correlation-ID` through logs and response headers for end-to-end tracing.
* **Config Validation at Startup** — `IValidateOptions<T>` with `ValidateOnStart()` prevents misconfigured apps from starting silently.
* **Response Compression** — Brotli + Gzip enabled for all responses.
* **EF Core Resilience** — `EnableRetryOnFailure` (3 retries, 10 s backoff) handles transient PostgreSQL failures automatically.
* **Reverse Proxy Ready** — `UseForwardedHeaders` correctly resolves client IPs and HTTPS scheme behind nginx, Azure App Gateway, or Kubernetes ingress.
* **JSON Consistency** — Global `camelCase` + `JsonStringEnumConverter` on all endpoints; enums always serialize as strings.
* **OpenTelemetry** — Distributed tracing (ASP.NET Core + HTTP Client + EF Core), metrics con Prometheus, y exportación OTLP a Jaeger, Datadog, o Azure Monitor.
* **CI/CD** — GitLab CI pipeline: build → unit tests → integration tests (Testcontainers + DinD) → Docker image on every push y MR.
* **Test Projects** — `Store003Api.UnitTests` (xUnit + NSubstitute + FluentAssertions) and `Store003Api.IntegrationTests` (Testcontainers + WebApplicationFactory).

---

## Available Endpoints

All routes are versioned under `/api/v1/`.

### Categories
| Method | Route | Operation |
|---|---|---|
| `GET` | `/api/v1/categories` | `GetAllCategoriesQuery` |
| `POST` | `/api/v1/categories` | `CreateCategoryCommand` |
| `PUT` | `/api/v1/categories/{id}` | `UpdateCategoryCommand` |
| `DELETE` | `/api/v1/categories/{id}` | `DeleteCategoryCommand` (soft) |

**GET /categories — query parameters:**

| Parameter | Type | Description |
|---|---|---|
| `page` | int | Page number (default: 1) |
| `pageSize` | int | Items per page, 1–100 (default: 10) |
| `search` | string | Case-insensitive filter on `name` and `description` |
| `sortField` | string | `name` (default) or `description` |
| `sortOrder` | string | `asc` (default) or `desc` |
| `status` | string | Comma-separated: `Active`, `Inactive` |

### Products
| Method | Route | Operation |
|---|---|---|
| `GET` | `/api/v1/products` | `GetProductsQuery` |
| `GET` | `/api/v1/products/{id}` | `GetProductByIdQuery` |
| `POST` | `/api/v1/products` | `CreateProductCommand` |
| `PUT` | `/api/v1/products/{id}` | `UpdateProductCommand` |
| `DELETE` | `/api/v1/products/{id}` | `DeleteProductCommand` (soft) |

**GET /products — query parameters:**

| Parameter | Type | Description |
|---|---|---|
| `page` | int | Page number (default: 1) |
| `pageSize` | int | Items per page, 1–100 (default: 10) |
| `search` | string | Case-insensitive filter on `name` |
| `sortField` | string | `name` (default) or `price` |
| `sortOrder` | string | `asc` (default) or `desc` |
| `status` | string | Comma-separated: `Active`, `Inactive` |
| `categoryId` | string | Comma-separated category GUIDs |
| `minPrice` | decimal | Minimum price (inclusive) |
| `maxPrice` | decimal | Maximum price (inclusive) |

### Health Checks
| Method | Route | Description |
|---|---|---|
| `GET` | `/health/live` | Liveness — always 200, public, no dependencies |
| `GET` | `/health/ready` | Readiness — checks PostgreSQL + Keycloak, requires JWT |

---

## Architecture Overview

```
Store003Api.Domain           ← Zero external dependencies. Entities, AggregateRoot, ValueObject, primitives.
Store003Api.Application      ← Use cases, custom Mediator, behaviors, abstractions, validators.
Store003Api.Infrastructure   ← EF Core, PostgreSQL, repositories, services, interceptors.
Store003Api.Api              ← Controllers, middleware, settings, DI bootstrap.
Store003Api.UnitTests        ← xUnit + NSubstitute + FluentAssertions (no I/O).
Store003Api.IntegrationTests ← Testcontainers + WebApplicationFactory (real PostgreSQL).
```

Dependency rule — strictly inward: `Api → Infrastructure → Application → Domain`

---

## Tech Stack

| Technology | Version | Purpose |
|---|---|---|
| .NET | 10.0 | Runtime |
| ASP.NET Core | 10.0 | Web framework |
| Entity Framework Core + Npgsql | 10.0 / 10.0.1 | ORM + PostgreSQL |
| Custom Mediator | — | CQRS pipeline (zero external deps) |
| FluentValidation | 12.1.1 | Command/Query validation |
| Serilog | 10.0.0 | Structured logging |
| Swashbuckle | 7.2.0 | Swagger / OpenAPI |
| Asp.Versioning | 8.1.1 | API versioning |
| JWT Bearer / Keycloak | 10.0.2 | Authentication (OIDC) |
| xUnit + NSubstitute + FluentAssertions | 2.9 / 5.3 / 6.12 | Unit testing |
| Testcontainers.PostgreSql | 4.1 | Integration testing |
| Docker + Docker Compose | — | Containerization |

---

## Documentation

1. [**Setup & Execution (SETUP.md)**](docs/SETUP.md) — Run locally or via Docker, environment variables, migrations.
2. [**Project Rules (PROJECT_RULES.md)**](docs/PROJECT_RULES.md) — Architecture boundaries, coding guidelines, how to add features.
3. [**Glossary (GLOSSARY.md)**](docs/GLOSSARY.md) — Definitions for every architectural concept used in this template.
4. [**Architecture Diagrams (ARCHITECTURE_DIAGRAM.md)**](docs/ARCHITECTURE_DIAGRAM.md) — Visual diagrams of request flow, layer dependencies, audit trail, domain events, and the mediator pipeline.
5. [**Architecture Structure (ARCHITECTURE_STRUCTURE.md)**](docs/ARCHITECTURE_STRUCTURE.md) — Full breakdown of layers, files, and patterns.
