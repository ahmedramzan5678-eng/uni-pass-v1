using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UniPass.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InvitationDispatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeliveryAttempts",
                table: "Invitations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "DeliveryId",
                table: "Invitations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryState",
                table: "Invitations",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DispatchUtc",
                table: "Invitations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invitations_DeliveryId",
                table: "Invitations",
                column: "DeliveryId",
                unique: true,
                filter: "[DeliveryId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Invitations_DispatchUtc",
                table: "Invitations",
                column: "DispatchUtc",
                filter: "[DispatchUtc] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invitations_DeliveryId",
                table: "Invitations");

            migrationBuilder.DropIndex(
                name: "IX_Invitations_DispatchUtc",
                table: "Invitations");

            migrationBuilder.DropColumn(
                name: "DeliveryAttempts",
                table: "Invitations");

            migrationBuilder.DropColumn(
                name: "DeliveryId",
                table: "Invitations");

            migrationBuilder.DropColumn(
                name: "DeliveryState",
                table: "Invitations");

            migrationBuilder.DropColumn(
                name: "DispatchUtc",
                table: "Invitations");
        }
    }
}
