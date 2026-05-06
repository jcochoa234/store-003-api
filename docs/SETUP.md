# ⚙️ Setup & Execution Guide

This guide covers how to run the Store003Api API locally using different methods.

## Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* [Docker Desktop](https://www.docker.com/products/docker-desktop) — required for integration tests (Testcontainers)
* [EF Core CLI Tools](https://learn.microsoft.com/en-us/ef/core/cli/dotnet) (`dotnet tool install --global dotnet-ef`)

---

## 🐳 Running with Docker (Recommended)
This approach spins up **PostgreSQL**, **Keycloak**, and the **API** simultaneously.

1. Open a terminal at the root of the project.
2. Run the following command:
   ```bash
   docker-compose up -d --build
   ```
3. Open your browser and navigate to: **[http://localhost:8080/swagger](http://localhost:8080/swagger)**

**Important:** The `api` service uses a healthcheck on the `db` container so it will only start once PostgreSQL is ready to accept connections. The API then auto-runs EF Core migrations and seeds sample data on startup (Development environment only).

**Included services:**

| Service | URL | Purpose |
|---|---|---|
| API + Swagger | `http://localhost:8080/swagger` | Main application |
| Jaeger UI | `http://localhost:16686` | Distributed traces (search by service `Store003Api.Api`) |
| Prometheus metrics | `http://localhost:8080/metrics` | Raw Prometheus metrics endpoint |
| Keycloak | `http://localhost:8081` | Identity provider |

> Database connection string used inside Docker:
> `Host=db;Database=SSTemplateDb;Username=postgres;Password=postgres`

### 🔄 Running with Hot-Reload (Development Workflow)
If you want to code live and have the Docker container automatically recompile every time you save a `.cs` file, use the development override file (`docker-compose.dev.yml`). This mounts your local source code into a `.NET SDK` container and runs `dotnet watch`:

1. Run this specific command:
   ```bash
   docker-compose -f docker-compose.yml -f docker-compose.dev.yml up
   ```
2. Any time you save a file in your editor, `dotnet watch` inside the container will automatically rebuild and restart the server, reflecting your changes instantly.

---

## 💻 Running Locally (Development Mode)
If you want to debug the application code locally using Visual Studio while keeping the database in Docker:

1. Start ONLY the Database via Docker Compose:
   ```bash
   docker-compose up -d db
   ```
2. Once the database is running on `localhost:5432`, you can launch the API project:
   ```bash
   dotnet run --project Store003Api.Api/Store003Api.Api.csproj
   ```
3. Open your browser and go to: **[http://localhost:5273/swagger](http://localhost:5273/swagger)**

---

## 🔐 Keycloak IAM Setup (Authentication)
This template uses **Keycloak** (OpenID Connect) for authentication. A development Keycloak container is included out-of-the-box in the `docker-compose.yml`.

1. Launch Keycloak running: `docker-compose up -d keycloak`.
2. Navigate to [http://localhost:8081](http://localhost:8081) and log in with the default credentials (`admin` / `admin`).
3. Create a new Realm named **SSTemplateRealm**.
4. Create a new Client named **account** (matching the `Audience` in `appsettings.json`). En la configuración del cliente, asegúrate de que **Client authentication** esté en OFF y que **Direct Access Grants** esté habilitado.
5. Súmate un usuario de prueba en el menú *Users*. Ve a la pestaña *Credentials*, ponle una contraseña y apaga el switch de "Temporary".
6. **Genera tu Token JWT**: Abre Postman o tu terminal y envía un POST a la URL de tokens de Keycloak:
   ```bash
   curl -X POST 'http://localhost:8081/realms/SSTemplateRealm/protocol/openid-connect/token' \
   --data-urlencode 'client_id=account' \
   --data-urlencode 'username=TU_USUARIO' \
   --data-urlencode 'password=TU_PASSWORD' \
   --data-urlencode 'grant_type=password'
   ```
7. ¡Listo! Copia el enorme string del `access_token` que te devuelve la respuesta JSON, y pégalo directamente en el botón **Authorize** de tu Swagger.

---

## 🌍 Environment Variables

You can override API settings natively using environment variables. In Docker Compose, nested JSON properties from `appsettings.json` are overridden using the double underscore `__` syntax.

### Environment Variables Used
* `ASPNETCORE_ENVIRONMENT`: Sets the execution environment (`Development`, `Production`, etc.).
* `ConnectionStrings__DefaultConnection`: Overrides the PostgreSQL connection string. Example: `Host=db;Database=SSTemplateDb;Username=postgres;Password=postgres`
* `JwtSettings__Authority`: Overrides the OpenID Connect Authority URL. Example: `http://localhost:8081/realms/SSTemplateRealm`
* `JwtSettings__Audience`: Sets the expected token audience. Example: `account`
* `JwtSettings__RequireHttpsMetadata`: Set to `false` in local development if HTTPS is not used.
* `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB`: Initial generic credentials for the PostgreSQL DB container.
* `KEYCLOAK_ADMIN` / `KEYCLOAK_ADMIN_PASSWORD`: Initial generic credentials for the Keycloak container.

---

## 🐘 Database Migrations
Always apply EF Core Migrations when modifying Domain Entities or Infrastructure Configurations. The `Store003Api.Api` project acts as the startup project for EF tooling.

**To add a new migration** (run from the solution root):
```bash
dotnet ef migrations add <MigrationName> -p Store003Api.Infrastructure/Store003Api.Infrastructure.csproj -s Store003Api.Api/Store003Api.Api.csproj
```

**To update the database manually** (if auto-migrate is disabled):
```bash
dotnet ef database update -p Store003Api.Infrastructure/Store003Api.Infrastructure.csproj -s Store003Api.Api/Store003Api.Api.csproj
```

**To install EF Core CLI tools** (if not already installed):
```bash
dotnet tool install --global dotnet-ef
```

> In `Development`, the API calls `context.Database.Migrate()` automatically on startup, so manual migration is only needed in staging/production.

---

## 🧪 Running Tests

### Unit Tests

Run the full unit test suite (no external dependencies required):

```bash
dotnet test Store003Api.UnitTests/Store003Api.UnitTests.csproj
```

Tests cover domain entities, command handlers, and FluentValidation validators using **NSubstitute** for mocks and **FluentAssertions** for assertions.

### Integration Tests

Integration tests require **Docker Desktop** running (Testcontainers starts a real PostgreSQL container automatically):

```bash
dotnet test Store003Api.IntegrationTests/Store003Api.IntegrationTests.csproj
```

The `IntegrationTestWebAppFactory` spins up a PostgreSQL 15 container, applies all EF Core migrations, and runs the API in-process via `WebApplicationFactory<Program>`.

### All tests

```bash
dotnet test Store003Api.slnx
```

---

## 🚀 CI/CD — GitLab CI

The template includes a ready-to-use GitLab CI pipeline at `.gitlab-ci.yml`. It runs automatically on every push and merge request to `main`, `master`, or `develop`.

**Pipeline stages and jobs:**

| Job | Stage | Qué hace |
|---|---|---|
| `build` | build | `dotnet restore` + `dotnet build -c Release`. Publica binarios como artifacts para jobs siguientes. |
| `unit-tests` | test | Ejecuta `Store003Api.UnitTests`. Sube resultados TRX y cobertura como artifacts. |
| `integration-tests` | test | Ejecuta `Store003Api.IntegrationTests` con Docker-in-Docker para Testcontainers. |
| `docker-build` | docker | `docker build` contra el Dockerfile. Descomenta las líneas de push para publicar al GitLab Container Registry. |

**Requisitos del GitLab Runner:**
- `build` y `unit-tests` requieren un runner con executor **Docker** estándar.
- `integration-tests` y `docker-build` requieren un runner con soporte de **Docker-in-Docker** (`privileged = true` en la config del runner).

**Para habilitar push al Container Registry**, descomenta en `.gitlab-ci.yml`:
```yaml
- docker login -u $CI_REGISTRY_USER -p $CI_REGISTRY_PASSWORD $CI_REGISTRY
- docker push $CI_REGISTRY_IMAGE:$CI_COMMIT_SHA
- docker push $CI_REGISTRY_IMAGE:latest
```

Estas variables (`CI_REGISTRY_*`) son inyectadas automáticamente por GitLab — no requieren configuración adicional.

---

## 🏭 Production Deployment Checklist

Before deploying, update `appsettings.Production.json` and replace all `REPLACE_WITH_*` placeholders:

| Key | Description |
|---|---|
| `JwtSettings.Authority` | Full Keycloak realm URL (e.g., `https://auth.mydomain.com/realms/MyRealm`) |
| `JwtSettings.Audience` | Client ID configured in Keycloak |
| `CorsSettings.AllowedOrigins` | Exact frontend URLs (e.g., `https://app.mydomain.com`) |
| `ConnectionStrings.DefaultConnection` | Production PostgreSQL connection string |
| `Observability.ServiceName` | Name shown in Jaeger / Datadog (e.g., `my-project-api`) |
| `Observability.OtlpEndpoint` | Your collector endpoint (e.g., `http://otel-collector:4317`) |

**Never** commit real credentials. Use environment variables, Docker secrets, Azure Key Vault, or AWS Secrets Manager to inject them at runtime.

---

### Database Schema (PostgreSQL)

| Table | Columns |
|---|---|
| `categories` | `id`, `name`, `description`, `status`, `created_at`, `updated_at` |
| `products` | `id`, `name`, `price`, `category_id` (FK), `status`, `created_at`, `updated_at` |
| `audit_entries` | `id`, `entity_name`, `action`, `timestamp`, `changed_by_id`, `changed_by`, `primary_key`, `old_values`, `new_values`, `affected_columns` |

- All column names use `snake_case`.
- `status` is an integer mapping to `StatusDataPolicy` enum (`Active=1`, `Inactive=2`, `Deleted=3`).
- Soft-deleted records (`status=3`) are filtered globally via EF Core `HasQueryFilter`.
- FK `products.category_id → categories.id` uses `ON DELETE RESTRICT` — you cannot hard-delete a category that has products.
