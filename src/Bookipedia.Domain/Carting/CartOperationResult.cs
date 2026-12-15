namespace Bookipedia.Domain.Carting;

/// <summary>Outcome of a cart mutation, with enough data for the JSON endpoints.</summary>
public record CartOperationResult(bool Success, string? Error, int ItemCount)
{
    public static CartOperationResult Ok(int itemCount) => new(true, null, itemCount);

    public static CartOperationResult Failed(string error, int itemCount = 0) => new(false, error, itemCount);
}
