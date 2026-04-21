using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConnectHub.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddTargetTokenUrlAndEncryptedSecret : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TargetTokenUrl",
                table: "Connections",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncryptedClientSecret",
                table: "ApiClients",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetTokenUrl",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "EncryptedClientSecret",
                table: "ApiClients");
        }
    }
}
