namespace Market.Domain.Common;

/// <summary>
/// A row protected against two requests that change it at the same moment (optimistic concurrency).
/// Every save of the row increases <see cref="Version"/>, and EF saves the row only if it still has the
/// version that was read; otherwise it throws DbUpdateConcurrencyException and the API answers 409.
/// </summary>
public interface IVersioned
{
    int Version { get; set; }
}
