using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSubjectUserIdToPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SubjectUserId",
                schema: "cfg",
                table: "Permissions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_SubjectUserId",
                schema: "cfg",
                table: "Permissions",
                column: "SubjectUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_SubjectUserId_ProjectId_ResourceType_ResourceIdentifier_Action",
                schema: "cfg",
                table: "Permissions",
                columns: new[] { "SubjectUserId", "ProjectId", "ResourceType", "ResourceIdentifier", "Action" },
                unique: true,
                filter: "[SubjectUserId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Permissions_SubjectUserId",
                schema: "cfg",
                table: "Permissions");

            migrationBuilder.DropIndex(
                name: "IX_Permissions_SubjectUserId_ProjectId_ResourceType_ResourceIdentifier_Action",
                schema: "cfg",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "SubjectUserId",
                schema: "cfg",
                table: "Permissions");
        }
    }
}
