using EnterpriseDeveloperPortal.Application.SavedOperations;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

/// <summary>
/// EF Core persistence entity for user-saved SQL queries and API requests.
/// Only metadata is stored — never passwords, tokens, or plaintext secrets.
/// </summary>
public class SavedOperationRecord
{
    public Guid                  Id            { get; set; }
    public Guid?                 UserId        { get; set; }

    /// <summary>Stored as int; see <see cref="SavedOperationType"/>.</summary>
    public int                   Type          { get; set; }

    public Guid?                 ProjectId     { get; set; }
    public Guid?                 EnvironmentId { get; set; }
    public string                Name          { get; set; } = string.Empty;

    /// <summary>JSON blob — operation-specific metadata, no secrets.</summary>
    public string                OperationData { get; set; } = "{}";

    public bool                  IsFavorite    { get; set; }
    public DateTime              CreatedAt     { get; set; }
    public DateTime?             LastUsedAt    { get; set; }
    public bool                  IsDeleted     { get; set; }
}
