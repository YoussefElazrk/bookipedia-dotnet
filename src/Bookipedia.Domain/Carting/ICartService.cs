namespace Bookipedia.Domain.Carting;

public interface ICartService
{
    Task<int> GetItemCountAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CartLine>> GetLinesAsync(string userId, CancellationToken cancellationToken = default);

    Task<CartOperationResult> AddAsync(string userId, int bookId, int quantity, CancellationToken cancellationToken = default);

    /// <summary>Sets an absolute quantity, clamped to 1..min(stock, max per line).</summary>
    Task<CartOperationResult> SetQuantityAsync(string userId, int bookId, int quantity, CancellationToken cancellationToken = default);

    Task<CartOperationResult> RemoveAsync(string userId, int bookId, CancellationToken cancellationToken = default);

    CartTotals CalculateTotals(IEnumerable<CartLine> lines);

    Task<CartTotals> GetTotalsAsync(string userId, CancellationToken cancellationToken = default);
}
