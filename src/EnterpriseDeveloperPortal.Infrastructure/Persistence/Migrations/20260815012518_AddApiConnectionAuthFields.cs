using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddApiConnectionAuthFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApiKeyHeaderName",
                schema: "prj",
                table: "ProjectApiConfigurations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BasicUsername",
                schema: "prj",
                table: "ProjectApiConfigurations",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncryptedApiKey",
                schema: "prj",
                table: "ProjectApiConfigurations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncryptedBasicPassword",
                schema: "prj",
                table: "ProjectApiConfigurations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncryptedBearerToken",
                schema: "prj",
                table: "ProjectApiConfigurations",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApiKeyHeaderName",
                schema: "prj",
                table: "ProjectApiConfigurations");

            migrationBuilder.DropColumn(
                name: "BasicUsername",
                schema: "prj",
                table: "ProjectApiConfigurations");

            migrationBuilder.DropColumn(
                name: "EncryptedApiKey",
                schema: "prj",
                table: "ProjectApiConfigurations");

            migrationBuilder.DropColumn(
                name: "EncryptedBasicPassword",
                schema: "prj",
                table: "ProjectApiConfigurations");

            migrationBuilder.DropColumn(
                name: "EncryptedBearerToken",
                schema: "prj",
                table: "ProjectApiConfigurations");
        }
    }
}
