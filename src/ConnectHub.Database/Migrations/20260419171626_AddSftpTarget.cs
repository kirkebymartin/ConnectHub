using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConnectHub.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddSftpTarget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TargetSftpHost",
                table: "Connections",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetSftpPasswordEncrypted",
                table: "Connections",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetSftpPath",
                table: "Connections",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TargetSftpPort",
                table: "Connections",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetSftpPrivateKeyEncrypted",
                table: "Connections",
                type: "nvarchar(max)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetSftpUsername",
                table: "Connections",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetSftpHost",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "TargetSftpPasswordEncrypted",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "TargetSftpPath",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "TargetSftpPort",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "TargetSftpPrivateKeyEncrypted",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "TargetSftpUsername",
                table: "Connections");
        }
    }
}
