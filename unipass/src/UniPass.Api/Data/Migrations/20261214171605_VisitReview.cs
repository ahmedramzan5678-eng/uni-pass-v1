using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UniPass.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class VisitReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Approved",
                table: "Visits",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewReason",
                table: "Visits",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedUtc",
                table: "Visits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewerId",
                table: "Visits",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Visits_ReviewerId",
                table: "Visits",
                column: "ReviewerId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Visit_Review",
                table: "Visits",
                sql: "([ReviewedUtc] IS NULL AND [ReviewerId] IS NULL AND [Approved] IS NULL AND [ReviewReason] IS NULL AND [EntryUtc] IS NULL) OR ([ReviewedUtc] IS NOT NULL AND [ReviewerId] IS NOT NULL AND [Approved] IS NOT NULL AND [ReviewReason] IS NOT NULL AND ([EntryUtc] IS NULL OR [Approved]=1))");

            migrationBuilder.AddForeignKey(
                name: "FK_Visits_AspNetUsers_ReviewerId",
                table: "Visits",
                column: "ReviewerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Visits_AspNetUsers_ReviewerId",
                table: "Visits");

            migrationBuilder.DropIndex(
                name: "IX_Visits_ReviewerId",
                table: "Visits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Visit_Review",
                table: "Visits");

            migrationBuilder.DropColumn(
                name: "Approved",
                table: "Visits");

            migrationBuilder.DropColumn(
                name: "ReviewReason",
                table: "Visits");

            migrationBuilder.DropColumn(
                name: "ReviewedUtc",
                table: "Visits");

            migrationBuilder.DropColumn(
                name: "ReviewerId",
                table: "Visits");
        }
    }
}
