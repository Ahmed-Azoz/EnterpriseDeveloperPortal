namespace EnterpriseDeveloperPortal.Application.SavedOperations;

/// <summary>Discriminates between saved SQL queries and saved API requests.</summary>
public enum SavedOperationType { SqlQuery = 1, ApiRequest = 2 }

/// <summary>
/// Domain model for a user-saved operation (SQL query or API request).
/// Only metadata is stored — never passwords, tokens, or decrypted connection strings.
/// </summary>
public sealed class SavedOperation
{
    public Guid                  Id            { get; set; }
    public Guid?                 UserId        { get; set; }
    public SavedOperationType    Type          { get; set; }
    public Guid?                 ProjectId     { get; set; }
    public Guid?                 EnvironmentId { get; set; }
    public string                Name          { get; set; } = string.Empty;

    /// <summary>
    /// JSON blob containing operation-specific metadata.
    /// For SQL: <c>{ "sql": "...", "tableName": "..." }</c>.
    /// For API: <c>{ "path": "...", "operationId": "...", "parameters": {...} }</c>.
    /// Never contains secrets.
    /// </summary>
    public string                OperationData { get; set; } = "{}";

    public bool                  IsFavorite    { get; set; }
    public DateTime              CreatedAt     { get; set; }
    public DateTime?             LastUsedAt    { get; set; }
}
