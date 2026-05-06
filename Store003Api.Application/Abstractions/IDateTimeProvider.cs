namespace Store003Api.Application.Abstractions;

/// <summary>
/// Abstraction over system time to enable deterministic testing.
/// UtcNow — always UTC, used for DB storage (timestamp with time zone).
/// Now     — local time in America/Phoenix (UTC-7, no DST).
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateTime Now { get; }
}
