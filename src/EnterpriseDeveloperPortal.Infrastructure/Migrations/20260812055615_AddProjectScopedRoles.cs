using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectScopedRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                schema: "cfg",
                table: "Roles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Roles_ProjectId",
                schema: "cfg",
                table: "Roles",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_ProjectId_Name",
                schema: "cfg",
                table: "Roles",
                columns: new[] { "ProjectId", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Roles_ProjectId",
                schema: "cfg",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Roles_ProjectId_Name",
                schema: "cfg",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                schema: "cfg",
                table: "Roles");
        }
    }
}
