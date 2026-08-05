namespace EnterpriseDeveloperPortal.Application.SavedOperations;

/// <summary>Persistence contract for user-saved operations.</summary>
public interface ISavedOperationRepository
{
    Task<IReadOnlyList<SavedOperation>> GetByUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<SavedOperation>> GetFavoritesByUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<SavedOperation>> GetRecentByUserAsync(Guid userId, int count = 10, CancellationToken ct = default);
    Task<SavedOperation?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(SavedOperation operation, CancellationToken ct = default);
    Task UpdateAsync(SavedOperation operation, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
