using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorProjectEnvironments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectIntegrations",
                schema: "prj");

            // Conditional/idempotent drops: some previously-applied (and since-removed) migrations
            // in this database's history may have already dropped these indexes. Guard against
            // "index does not exist" failures so this migration succeeds regardless of prior state.
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Projects_Name' AND object_id = OBJECT_ID(N'[prj].[Projects]'))
                    DROP INDEX [IX_Projects_Name] ON [prj].[Projects];
            ");

            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Categories_Name' AND object_id = OBJECT_ID(N'[prj].[Categories]'))
                    DROP INDEX [IX_Categories_Name] ON [prj].[Categories];
            ");

            migrationBuilder.CreateTable(
                name: "ProjectEnvironments",
                schema: "prj",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnvironmentType = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectEnvironments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectEnvironments_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "prj",
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectApiConfigurations",
                schema: "prj",
                columns: table => new
                {
                    EnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SwaggerUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TokenApiUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AuthenticationType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClientId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EncryptedClientSecret = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ApiVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TimeoutSeconds = table.Column<int>(type: "int", nullable: false, defaultValue: 30)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectApiConfigurations", x => x.EnvironmentId);
                    table.ForeignKey(
                        name: "FK_ProjectApiConfigurations_ProjectEnvironments_EnvironmentId",
                        column: x => x.EnvironmentId,
                        principalSchema: "prj",
                        principalTable: "ProjectEnvironments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectDatabaseConnections",
                schema: "prj",
                columns: table => new
                {
                    EnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DatabaseProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Server = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DatabaseName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AuthenticationType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Username = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EncryptedPassword = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EncryptConnection = table.Column<bool>(type: "bit", nullable: false),
                    TrustServerCertificate = table.Column<bool>(type: "bit", nullable: false),
                    ConnectionTimeout = table.Column<int>(type: "int", nullable: false, defaultValue: 30)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectDatabaseConnections", x => x.EnvironmentId);
                    table.ForeignKey(
                        name: "FK_ProjectDatabaseConnections_ProjectEnvironments_EnvironmentId",
                        column: x => x.EnvironmentId,
                        principalSchema: "prj",
                        principalTable: "ProjectEnvironments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectFeatures",
                schema: "prj",
                columns: table => new
                {
                    EnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SqlExplorerEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ApiExplorerEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    UpdateEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeleteEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    AuditEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ExportEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectFeatures", x => x.EnvironmentId);
                    table.ForeignKey(
                        name: "FK_ProjectFeatures_ProjectEnvironments_EnvironmentId",
                        column: x => x.EnvironmentId,
                        principalSchema: "prj",
                        principalTable: "ProjectEnvironments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Seed two environments for every project that already exists in the database.
            // New projects created after this migration get their environments from CreateProjectCommandHandler.
            migrationBuilder.Sql(@"
                INSERT INTO [prj].[ProjectEnvironments]
                    (Id, ProjectId, EnvironmentType, Name, IsActive, CreationTime, IsDeleted)
                SELECT
                    NEWID(), Id, 1, N'Production', 1, GETUTCDATE(), 0
                FROM [prj].[Projects]
                WHERE IsDeleted = 0;

                INSERT INTO [prj].[ProjectEnvironments]
                    (Id, ProjectId, EnvironmentType, Name, IsActive, CreationTime, IsDeleted)
                SELECT
                    NEWID(), Id, 2, N'Pre-Production', 1, GETUTCDATE(), 0
                FROM [prj].[Projects]
                WHERE IsDeleted = 0;

                -- Seed empty sub-entity rows for every new environment so the Details page always has something to render
                INSERT INTO [prj].[ProjectDatabaseConnections] (EnvironmentId, ConnectionTimeout)
                SELECT Id, 30 FROM [prj].[ProjectEnvironments] WHERE IsDeleted = 0;

                INSERT INTO [prj].[ProjectApiConfigurations] (EnvironmentId, TimeoutSeconds)
                SELECT Id, 30 FROM [prj].[ProjectEnvironments] WHERE IsDeleted = 0;

                INSERT INTO [prj].[ProjectFeatures] (EnvironmentId, SqlExplorerEnabled, ApiExplorerEnabled, UpdateEnabled, DeleteEnabled, AuditEnabled, ExportEnabled)
                SELECT Id, 0, 0, 0, 0, 1, 0 FROM [prj].[ProjectEnvironments] WHERE IsDeleted = 0;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectEnvironments_ProjectId_EnvironmentType",
                schema: "prj",
                table: "ProjectEnvironments",
                columns: new[] { "ProjectId", "EnvironmentType" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectApiConfigurations",
                schema: "prj");

            migrationBuilder.DropTable(
                name: "ProjectDatabaseConnections",
                schema: "prj");

            migrationBuilder.DropTable(
                name: "ProjectFeatures",
                schema: "prj");

            migrationBuilder.DropTable(
                name: "ProjectEnvironments",
                schema: "prj");

            migrationBuilder.CreateTable(
                name: "ProjectIntegrations",
                schema: "prj",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConfigurationJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IntegrationType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectIntegrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectIntegrations_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "prj",
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Name",
                schema: "prj",
                table: "Projects",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                schema: "prj",
                table: "Categories",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectIntegrations_IntegrationType",
                schema: "prj",
                table: "ProjectIntegrations",
                column: "IntegrationType");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectIntegrations_ProjectId",
                schema: "prj",
                table: "ProjectIntegrations",
                column: "ProjectId");
        }
    }
}
