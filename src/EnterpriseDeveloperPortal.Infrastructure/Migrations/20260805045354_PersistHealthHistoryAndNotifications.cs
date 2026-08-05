using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PersistHealthHistoryAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "mon");

            migrationBuilder.EnsureSchema(
                name: "ntf");

            migrationBuilder.CreateTable(
                name: "ConnectionHealthHistory",
                schema: "mon",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnvironmentName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ResponseTimeMs = table.Column<long>(type: "bigint", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FailureCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectionHealthHistory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                schema: "ntf",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectionHealthHistory_EnvironmentId",
                schema: "mon",
                table: "ConnectionHealthHistory",
                column: "EnvironmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ConnectionHealthHistory_EnvironmentId_Timestamp",
                schema: "mon",
                table: "ConnectionHealthHistory",
                columns: new[] { "EnvironmentId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectionHealthHistory_Timestamp",
                schema: "mon",
                table: "ConnectionHealthHistory",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_IsRead",
                schema: "ntf",
                table: "Notifications",
                column: "IsRead");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_Timestamp",
                schema: "ntf",
                table: "Notifications",
                column: "Timestamp");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConnectionHealthHistory",
                schema: "mon");

            migrationBuilder.DropTable(
                name: "Notifications",
                schema: "ntf");
        }
    }
}
