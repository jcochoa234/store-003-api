namespace Store003Api.Application.Abstractions;

/// <summary>
/// Provides identity information about the currently authenticated user.
/// Used by the audit trail to record who performed each operation.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    string? UserName { get; }
}
