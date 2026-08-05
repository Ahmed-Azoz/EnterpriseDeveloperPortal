using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnterpriseResourceDiscovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "cfg",
                table: "Resources",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSyncedAt",
                schema: "cfg",
                table: "Resources",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Metadata",
                schema: "cfg",
                table: "Resources",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                schema: "cfg",
                table: "Resources",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Resources_Source_IsActive",
                schema: "cfg",
                table: "Resources",
                columns: new[] { "Source", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Resources_Source_IsActive",
                schema: "cfg",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "cfg",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "LastSyncedAt",
                schema: "cfg",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "Metadata",
                schema: "cfg",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "Source",
                schema: "cfg",
                table: "Resources");
        }
    }
}
