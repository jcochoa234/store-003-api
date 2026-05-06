namespace Store003Api.Api.Authorization;

/// <summary>
/// Defines the named authorization policies used across the API.
/// These policies map to roles assigned in Keycloak under the configured realm.
///
/// Usage in controllers:
///   [Authorize(Policy = AuthorizationPolicies.It)]
///   [Authorize(Policy = AuthorizationPolicies.Supervisor)]
///
/// Keycloak setup:
///   1. In your realm, create roles: "it", "supervisor"
///   2. Assign roles to users or client scopes
///   3. Roles arrive in the JWT under the "realm_access.roles" claim (configured via RoleClaimType in JwtSettings)
///   4. The ClaimsTransformation in Program.cs flattens them so [Authorize(Roles="it")] works
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>Full access — create, update, delete operations.</summary>
    public const string It = "It";

    /// <summary>Elevated access — create and update, but not delete.</summary>
    public const string Supervisor = "Supervisor";

    /// <summary>Read-only access — GET operations only.</summary>
    public const string Standard = "Standard";
}
