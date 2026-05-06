using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Store003Api.Api.Authorization;
using Store003Api.Api.Settings;
using Store003Api.Application;
using Store003Api.Infrastructure;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Bind strongly-typed settings
var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException($"Missing configuration section '{JwtSettings.SectionName}'.");

var corsSettings = builder.Configuration
    .GetSection(CorsSettings.SectionName)
    .Get<CorsSettings>() ?? new CorsSettings();

builder.Services.AddOptions<JwtSettings>()
    .Bind(builder.Configuration.GetSection(JwtSettings.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<JwtSettings>, JwtSettingsValidation>();

builder.Services.Configure<CorsSettings>(builder.Configuration.GetSection(CorsSettings.SectionName));

// 0. Forwarded Headers — must be configured before any middleware that reads IP or scheme
//    Required for correct behavior behind reverse proxies (nginx, Azure App Gateway, AWS ALB, Kubernetes ingress)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Trust all proxies in containerized / cloud environments.
    // Restrict to specific proxy IPs in production if the deployment is known.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Consistent camelCase responses across all endpoints
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        // Serialize enums as strings (e.g., "Active" instead of 1)
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Omit null values from responses
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });
builder.Services.AddEndpointsApiExplorer();

// 1. API Versioning
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
}).AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// 2. CORS — driven by CorsSettings.AllowedOrigins
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowAll = corsSettings.AllowedOrigins.Length == 0
                    || corsSettings.AllowedOrigins is ["*"];

        if (allowAll)
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        else
            policy.WithOrigins(corsSettings.AllowedOrigins).AllowAnyMethod().AllowAnyHeader();
    });
});

// 3. Rate Limiting — fixed window, 100 req/min per authenticated user or IP
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.Identity?.Name ?? httpContext.Request.Headers.Host.ToString(),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 100,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));
});

// 4. Response Compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

// 5. Swagger with JWT Bearer
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter the JWT token **_only_** (without the 'Bearer ' prefix).",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// 6. JWT Authentication (Keycloak OIDC)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = jwtSettings.Authority;
        options.Audience = jwtSettings.Audience;
        options.RequireHttpsMetadata = jwtSettings.RequireHttpsMetadata;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Authority,
            ValidateLifetime = true,
            NameClaimType = "preferred_username",
            RoleClaimType = ClaimTypes.Role
        };

        // Keycloak stores roles under realm_access.roles in the JWT.
        // This event flattens them into standard ClaimTypes.Role claims so that
        // [Authorize(Roles = "it")] and policy-based RequireRole work correctly.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = ctx =>
            {
                if (ctx.Principal?.Identity is not ClaimsIdentity identity) return Task.CompletedTask;

                var realmAccessClaim = ctx.Principal.FindFirst("realm_access");
                if (realmAccessClaim is null) return Task.CompletedTask;

                using var doc = JsonDocument.Parse(realmAccessClaim.Value);
                if (!doc.RootElement.TryGetProperty("roles", out var rolesElement)) return Task.CompletedTask;

                foreach (var role in rolesElement.EnumerateArray())
                {
                    var roleName = role.GetString();
                    if (!string.IsNullOrWhiteSpace(roleName))
                        identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
                }

                return Task.CompletedTask;
            }
        };
    });

// Authorization policies — map to Keycloak realm roles.
// Roles are extracted from the JWT realm_access.roles claim by OnTokenValidated above.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthorizationPolicies.It,         policy => policy.RequireRole("it"))
    .AddPolicy(AuthorizationPolicies.Supervisor, policy => policy.RequireRole("it", "supervisor"))
    .AddPolicy(AuthorizationPolicies.Standard,   policy => policy.RequireRole("it", "supervisor", "standard"));

// 7. Application + Infrastructure layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// 8. OpenTelemetry — Distributed Tracing + Metrics
var observabilitySettings = builder.Configuration
    .GetSection(ObservabilitySettings.SectionName)
    .Get<ObservabilitySettings>() ?? new ObservabilitySettings();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(
            serviceName: observabilitySettings.ServiceName,
            serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation(options =>
            {
                options.RecordException = true;
                // Exclude health check noise from traces
                options.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health");
            })
            .AddHttpClientInstrumentation(options => options.RecordException = true)
            .AddEntityFrameworkCoreInstrumentation();

        if (!string.IsNullOrWhiteSpace(observabilitySettings.OtlpEndpoint))
            tracing.AddOtlpExporter(options =>
                options.Endpoint = new Uri(observabilitySettings.OtlpEndpoint));

        if (observabilitySettings.EnableConsoleExporter)
            tracing.AddConsoleExporter();
    })
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddPrometheusExporter());

// 9. Health Checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!)
    .AddUrlGroup(
        new Uri(jwtSettings.Authority + "/.well-known/openid-configuration"),
        name: "Keycloak OIDC");

// ─── Build ──────────────────────────────────────────────────────────────────

var app = builder.Build();

// Auto-migrate and seed on startup (Development only)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider
        .GetRequiredService<Store003Api.Infrastructure.Persistence.ApplicationDbContext>();

    context.Database.Migrate();
    await Store003Api.Infrastructure.Persistence.ApplicationDbContextSeed
        .SeedSampleDataAsync(context);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseForwardedHeaders();
app.UseMiddleware<Store003Api.Api.Middleware.SecurityHeadersMiddleware>();
app.UseMiddleware<Store003Api.Api.Middleware.CorrelationIdMiddleware>();
app.UseResponseCompression();
app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseMiddleware<Store003Api.Api.Middleware.ExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

// Liveness — always returns 200, no dependency checks, public
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResultStatusCodes = { [HealthStatus.Healthy] = StatusCodes.Status200OK }
});

// Readiness — checks PostgreSQL + Keycloak, requires authentication
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description
            })
        });
        await ctx.Response.WriteAsync(result);
    }
}).RequireAuthorization();

app.MapControllers();

// Prometheus metrics scraping endpoint — consumed by Prometheus or compatible tools.
// Restrict access in production (e.g., require internal network or an API key).
app.MapPrometheusScrapingEndpoint("/metrics").AllowAnonymous();

app.Run();
