using Microsoft.Data.SqlClient;
using Xunit;

namespace EnterpriseDeveloperPortal.E2E.Fixtures;

/// <summary>
/// Test-only, disposable database fixture that provisions two ISOLATED SQL Server databases used
/// exclusively by the Priority 11 multi-environment E2E matrix:
///
///   EnterpriseDeveloperPortal_E2E_Dev  - seeded with Customers + DevOrders
///   EnterpriseDeveloperPortal_E2E_Prod - seeded with Customers + ProdOrders
///
/// Both databases intentionally share the "Customers" table name so tests can prove that
/// resource/permission isolation is keyed by (ProjectId, EnvironmentId, ResourceName) and not by
/// table name alone (see ResourceDiscoveryService.UpsertAsync composite key).
///
/// This fixture does NOT touch any real/shared/production database: it creates brand-new,
/// uniquely-named databases on the same local SQL Server instance already used by the other E2E
/// fixtures (WebAppFixture / EnterpriseDeveloperPortal_ExplorerTestDb) and drops them on dispose.
/// No EF migrations are involved because these databases are pure discovery *targets* (simulating
/// a customer's external Development/Production databases), not application-owned schema.
/// </summary>
public sealed class MultiEnvDbFixture : IAsyncLifetime
{
    public const string DevDatabaseName  = "EnterpriseDeveloperPortal_E2E_Dev";
    public const string ProdDatabaseName = "EnterpriseDeveloperPortal_E2E_Prod";

    public string Server   { get; } = Environment.GetEnvironmentVariable("E2E_DB_SERVER") ?? ".";
    public string Username { get; } = Environment.GetEnvironmentVariable("E2E_DB_USER") ?? "sa";
    public string Password { get; } = Environment.GetEnvironmentVariable("E2E_DB_PASSWORD") ?? "sa";

    private string MasterConnectionString =>
        $"Server={Server};Database=master;User Id={Username};Password={Password};TrustServerCertificate=True;";

    public async Task InitializeAsync()
    {
        await DropDatabaseIfExistsAsync(DevDatabaseName);
        await DropDatabaseIfExistsAsync(ProdDatabaseName);

        await CreateDatabaseAsync(DevDatabaseName);
        await CreateDatabaseAsync(ProdDatabaseName);

        await SeedDevDatabaseAsync();
        await SeedProdDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        await DropDatabaseIfExistsAsync(DevDatabaseName);
        await DropDatabaseIfExistsAsync(ProdDatabaseName);
    }

    private async Task CreateDatabaseAsync(string dbName)
    {
        await using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"CREATE DATABASE [{dbName}];";
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task DropDatabaseIfExistsAsync(string dbName)
    {
        await using var connection = new SqlConnection(MasterConnectionString);
        await connection.OpenAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $@"
IF DB_ID('{dbName}') IS NOT NULL
BEGIN
    ALTER DATABASE [{dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [{dbName}];
END";
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task SeedDevDatabaseAsync()
    {
        var connectionString = $"Server={Server};Database={DevDatabaseName};User Id={Username};Password={Password};TrustServerCertificate=True;";
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE dbo.Customers (Id INT IDENTITY PRIMARY KEY, Name NVARCHAR(200) NOT NULL);
CREATE TABLE dbo.DevOrders (Id INT IDENTITY PRIMARY KEY, CustomerId INT NOT NULL, Note NVARCHAR(200) NULL);
INSERT INTO dbo.Customers (Name) VALUES ('Dev Customer 1'), ('Dev Customer 2');
INSERT INTO dbo.DevOrders (CustomerId, Note) VALUES (1, 'dev order');";
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task SeedProdDatabaseAsync()
    {
        var connectionString = $"Server={Server};Database={ProdDatabaseName};User Id={Username};Password={Password};TrustServerCertificate=True;";
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE dbo.Customers (Id INT IDENTITY PRIMARY KEY, Name NVARCHAR(200) NOT NULL);
CREATE TABLE dbo.ProdOrders (Id INT IDENTITY PRIMARY KEY, CustomerId INT NOT NULL, Note NVARCHAR(200) NULL);
INSERT INTO dbo.Customers (Name) VALUES ('Prod Customer 1'), ('Prod Customer 2');
INSERT INTO dbo.ProdOrders (CustomerId, Note) VALUES (1, 'prod order');";
        await cmd.ExecuteNonQueryAsync();
    }
}
