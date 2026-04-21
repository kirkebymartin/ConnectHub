using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConnectHub.Database.Migrations
{
    /// <inheritdoc />
    public partial class ConnectionApiClientLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetAuthMethod",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "TargetCredentialsJson",
                table: "Connections");

            migrationBuilder.AddColumn<Guid>(
                name: "SourceApiClientId",
                table: "Connections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TargetApiClientId",
                table: "Connections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Connections_SourceApiClientId",
                table: "Connections",
                column: "SourceApiClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Connections_TargetApiClientId",
                table: "Connections",
                column: "TargetApiClientId");

            migrationBuilder.AddForeignKey(
                name: "FK_Connections_ApiClients_SourceApiClientId",
                table: "Connections",
                column: "SourceApiClientId",
                principalTable: "ApiClients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Connections_ApiClients_TargetApiClientId",
                table: "Connections",
                column: "TargetApiClientId",
                principalTable: "ApiClients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Connections_ApiClients_SourceApiClientId",
                table: "Connections");

            migrationBuilder.DropForeignKey(
                name: "FK_Connections_ApiClients_TargetApiClientId",
                table: "Connections");

            migrationBuilder.DropIndex(
                name: "IX_Connections_SourceApiClientId",
                table: "Connections");

            migrationBuilder.DropIndex(
                name: "IX_Connections_TargetApiClientId",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "SourceApiClientId",
                table: "Connections");

            migrationBuilder.DropColumn(
                name: "TargetApiClientId",
                table: "Connections");

            migrationBuilder.AddColumn<int>(
                name: "TargetAuthMethod",
                table: "Connections",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TargetCredentialsJson",
                table: "Connections",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
