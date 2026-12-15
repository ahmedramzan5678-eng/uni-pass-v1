using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UniPass.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CampusLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RelatedArea",
                table: "InboxItems",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RelatedId",
                table: "InboxItems",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Complaints",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Inbox_Related",
                table: "InboxItems",
                sql: "([RelatedArea] IS NULL AND [RelatedId] IS NULL) OR ([RelatedArea] IS NOT NULL AND [RelatedId] IS NOT NULL AND LEN([RelatedId])>0 AND [RelatedArea] IN ('marks','corrections','cases','leave','loans','visits','sessions','enrollments','assignments'))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Complaint_Category",
                table: "Complaints",
                sql: "[Category] IS NULL OR [Category] IN ('Academic','Attendance','Library','Campus Services','Other')");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_TargetId_OccurredUtc",
                table: "AuditEvents",
                columns: new[] { "TargetId", "OccurredUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Inbox_Related",
                table: "InboxItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Complaint_Category",
                table: "Complaints");

            migrationBuilder.DropIndex(
                name: "IX_AuditEvents_TargetId_OccurredUtc",
                table: "AuditEvents");

            migrationBuilder.DropColumn(
                name: "RelatedArea",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "RelatedId",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Complaints");
        }
    }
}
