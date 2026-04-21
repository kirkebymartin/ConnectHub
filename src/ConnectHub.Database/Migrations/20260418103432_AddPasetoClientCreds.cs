using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConnectHub.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddPasetoClientCreds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "DisplayName",
                table: "ApiClients",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "AllowedScopes",
                table: "ApiClients",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ApplicationSystemId",
                table: "ApiClients",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClientSecretHash",
                table: "ApiClients",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastUsedAt",
                table: "ApiClients",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApiClients_ApplicationSystemId",
                table: "ApiClients",
                column: "ApplicationSystemId");

            migrationBuilder.AddForeignKey(
                name: "FK_ApiClients_ApplicationSystems_ApplicationSystemId",
                table: "ApiClients",
                column: "ApplicationSystemId",
                principalTable: "ApplicationSystems",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApiClients_ApplicationSystems_ApplicationSystemId",
                table: "ApiClients");

            migrationBuilder.DropIndex(
                name: "IX_ApiClients_ApplicationSystemId",
                table: "ApiClients");

            migrationBuilder.DropColumn(
                name: "ApplicationSystemId",
                table: "ApiClients");

            migrationBuilder.DropColumn(
                name: "ClientSecretHash",
                table: "ApiClients");

            migrationBuilder.DropColumn(
                name: "LastUsedAt",
                table: "ApiClients");

            migrationBuilder.AlterColumn<string>(
                name: "DisplayName",
                table: "ApiClients",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "AllowedScopes",
                table: "ApiClients",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
