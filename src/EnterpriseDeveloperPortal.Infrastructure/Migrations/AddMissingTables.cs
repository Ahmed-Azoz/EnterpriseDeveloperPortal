using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    [DbContext(typeof(EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext))]
    [Migration("20260802_AddMissingTables")]
    public partial class AddMissingTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Schemas ────────────────────────────────────────────────────────────
            migrationBuilder.EnsureSchema(name: "aud");
            migrationBuilder.EnsureSchema(name: "adm");
            migrationBuilder.EnsureSchema(name: "cfg");

            // ── aud.Audits ─────────────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "Audits",
                schema: "aud",
                columns: table => new
                {
                    Id                  = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType           = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Timestamp           = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserId              = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserName            = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResourceType        = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResourceIdentifier  = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Action              = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OldValuesJson       = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValuesJson       = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeletedSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExecutionTimeMs     = table.Column<long>(type: "bigint", nullable: false),
                    Browser             = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress           = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CorrelationId       = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Endpoint            = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReplayData          = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime        = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModificationTime= table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted           = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion          = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Audits", x => x.Id));

            migrationBuilder.CreateIndex(
                name:   "IX_Audits_Timestamp",
                schema: "aud",
                table:  "Audits",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name:   "IX_Audits_UserId",
                schema: "aud",
                table:  "Audits",
                column: "UserId");

            // ── adm.Settings ───────────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "adm",
                columns: table => new
                {
                    Id                   = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key                  = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Value                = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Description          = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreationTime         = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted            = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion           = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Settings", x => x.Id));

            migrationBuilder.CreateIndex(
                name:    "IX_Settings_Key",
                schema:  "adm",
                table:   "Settings",
                column:  "Key",
                unique:  true);

            // ── cfg.Roles ──────────────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "Roles",
                schema: "cfg",
                columns: table => new
                {
                    Id                   = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name                 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description          = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreationTime         = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted            = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion           = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Roles", x => x.Id));

            // ── cfg.Permissions ────────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "Permissions",
                schema: "cfg",
                columns: table => new
                {
                    Id                   = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId            = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResourceType         = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ResourceIdentifier   = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Action               = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description          = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreationTime         = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted            = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion           = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Permissions", x => x.Id));

            migrationBuilder.CreateIndex(
                name:   "IX_Permissions_ProjectId",
                schema: "cfg",
                table:  "Permissions",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name:    "IX_Permissions_ResourceType_ResourceIdentifier_Action",
                schema:  "cfg",
                table:   "Permissions",
                columns: new[] { "ResourceType", "ResourceIdentifier", "Action" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Permissions", schema: "cfg");
            migrationBuilder.DropTable(name: "Roles",       schema: "cfg");
            migrationBuilder.DropTable(name: "Settings",    schema: "adm");
            migrationBuilder.DropTable(name: "Audits",      schema: "aud");
        }
    }
}
