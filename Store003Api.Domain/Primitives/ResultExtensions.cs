namespace Store003Api.Domain.Primitives;

/// <summary>
/// Functional extension methods for <see cref="Result"/> and <see cref="Result{TValue}"/>.
/// Allows railway-oriented programming in handlers and controllers.
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Executes <paramref name="onSuccess"/> when the result is successful,
    /// otherwise executes <paramref name="onFailure"/>.
    /// </summary>
    public static TOut Match<TValue, TOut>(
        this Result<TValue> result,
        Func<TValue, TOut> onSuccess,
        Func<Error, TOut> onFailure)
        => result.IsSuccess ? onSuccess(result.Value) : onFailure(result.Error);

    /// <summary>
    /// Executes <paramref name="onSuccess"/> when the result is successful,
    /// otherwise executes <paramref name="onFailure"/>.
    /// </summary>
    public static TOut Match<TOut>(
        this Result result,
        Func<TOut> onSuccess,
        Func<Error, TOut> onFailure)
        => result.IsSuccess ? onSuccess() : onFailure(result.Error);
}
