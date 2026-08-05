using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnterpriseAuthorizationEngine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Effect",
                schema: "cfg",
                table: "Permissions",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Priority",
                schema: "cfg",
                table: "Permissions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ResourceId",
                schema: "cfg",
                table: "Permissions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConnectionName",
                schema: "aud",
                table: "Audits",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EnvironmentId",
                schema: "aud",
                table: "Audits",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ExecutionDurationTicks",
                schema: "aud",
                table: "Audits",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                schema: "aud",
                table: "Audits",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PermissionAssignments",
                schema: "cfg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PermissionAssignments_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalSchema: "cfg",
                        principalTable: "Permissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Resources",
                schema: "cfg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResourceType = table.Column<int>(type: "int", nullable: false),
                    ResourceName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Resources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Resources_ProjectEnvironments_EnvironmentId",
                        column: x => x.EnvironmentId,
                        principalSchema: "prj",
                        principalTable: "ProjectEnvironments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Resources_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "prj",
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissions",
                schema: "cfg",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissions", x => new { x.RoleId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_RolePermissions_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalSchema: "cfg",
                        principalTable: "Permissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RolePermissions_Roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "cfg",
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_ResourceId",
                schema: "cfg",
                table: "Permissions",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_Audits_EnvironmentId",
                schema: "aud",
                table: "Audits",
                column: "EnvironmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Audits_ProjectId",
                schema: "aud",
                table: "Audits",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionAssignments_PermissionId",
                schema: "cfg",
                table: "PermissionAssignments",
                column: "PermissionId");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionAssignments_SubjectUserId",
                schema: "cfg",
                table: "PermissionAssignments",
                column: "SubjectUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionAssignments_SubjectUserId_PermissionId",
                schema: "cfg",
                table: "PermissionAssignments",
                columns: new[] { "SubjectUserId", "PermissionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Resources_EnvironmentId",
                schema: "cfg",
                table: "Resources",
                column: "EnvironmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_ProjectId",
                schema: "cfg",
                table: "Resources",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_ProjectId_EnvironmentId_ResourceType_ResourceName",
                schema: "cfg",
                table: "Resources",
                columns: new[] { "ProjectId", "EnvironmentId", "ResourceType", "ResourceName" },
                unique: true,
                filter: "[ProjectId] IS NOT NULL AND [EnvironmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissions_PermissionId",
                schema: "cfg",
                table: "RolePermissions",
                column: "PermissionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Permissions_Resources_ResourceId",
                schema: "cfg",
                table: "Permissions",
                column: "ResourceId",
                principalSchema: "cfg",
                principalTable: "Resources",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Permissions_Resources_ResourceId",
                schema: "cfg",
                table: "Permissions");

            migrationBuilder.DropTable(
                name: "PermissionAssignments",
                schema: "cfg");

            migrationBuilder.DropTable(
                name: "Resources",
                schema: "cfg");

            migrationBuilder.DropTable(
                name: "RolePermissions",
                schema: "cfg");

            migrationBuilder.DropIndex(
                name: "IX_Permissions_ResourceId",
                schema: "cfg",
                table: "Permissions");

            migrationBuilder.DropIndex(
                name: "IX_Audits_EnvironmentId",
                schema: "aud",
                table: "Audits");

            migrationBuilder.DropIndex(
                name: "IX_Audits_ProjectId",
                schema: "aud",
                table: "Audits");

            migrationBuilder.DropColumn(
                name: "Effect",
                schema: "cfg",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "Priority",
                schema: "cfg",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "ResourceId",
                schema: "cfg",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "ConnectionName",
                schema: "aud",
                table: "Audits");

            migrationBuilder.DropColumn(
                name: "EnvironmentId",
                schema: "aud",
                table: "Audits");

            migrationBuilder.DropColumn(
                name: "ExecutionDurationTicks",
                schema: "aud",
                table: "Audits");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                schema: "aud",
                table: "Audits");
        }
    }
}
