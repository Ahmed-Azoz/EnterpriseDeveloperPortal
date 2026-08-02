namespace EnterpriseDeveloperPortal.SharedKernel.Entities;

/// <summary>
/// Marker base class for aggregate roots.
/// Inherits identity and soft-delete semantics from <see cref="BaseEntity{TKey}"/>.
/// Domain logic that affects an aggregate's invariants should be expressed as methods on
/// types that derive from this class rather than on the plain entity type.
/// </summary>
/// <typeparam name="TKey">The type of the primary key.</typeparam>
public abstract class AggregateRoot<TKey> : BaseEntity<TKey>
{
}
