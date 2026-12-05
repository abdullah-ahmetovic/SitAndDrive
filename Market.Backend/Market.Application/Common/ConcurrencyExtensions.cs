using Market.Domain.Common;

namespace Market.Application.Common;

public static class ConcurrencyExtensions
{
    /// <summary>
    /// Saves the row with the next <see cref="IVersioned.Version"/> although none of its values changed.
    /// A handler calls it for the row its check depends on (the invoice for a refund, the car for an approval):
    /// two requests that read that row at the same moment then cannot both save, the second gets 409.
    /// </summary>
    public static void MarkChanged<T>(this DbSet<T> set, T entity) where T : class, IVersioned =>
        set.Entry(entity).Property(x => x.Version).IsModified = true;
}
