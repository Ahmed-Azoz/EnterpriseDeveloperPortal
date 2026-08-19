using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddApiHealthHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiHealthHistory",
                schema: "mon",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnvironmentName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CheckedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsAvailable = table.Column<bool>(type: "bit", nullable: false),
                    ResponseTimeMs = table.Column<long>(type: "bigint", nullable: false),
                    HttpStatusCode = table.Column<int>(type: "int", nullable: true),
                    ConsecutiveFailures = table.Column<int>(type: "int", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiHealthHistory", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiHealthHistory_CheckedAt",
                schema: "mon",
                table: "ApiHealthHistory",
                column: "CheckedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ApiHealthHistory_EnvironmentId",
                schema: "mon",
                table: "ApiHealthHistory",
                column: "EnvironmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ApiHealthHistory_EnvironmentId_CheckedAt",
                schema: "mon",
                table: "ApiHealthHistory",
                columns: new[] { "EnvironmentId", "CheckedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiHealthHistory",
                schema: "mon");
        }
    }
}
