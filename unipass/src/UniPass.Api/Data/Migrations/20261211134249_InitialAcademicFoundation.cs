using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UniPass.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialAcademicFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseOfferings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SectionCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TermCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseOfferings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RfidCards",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Identifier = table.Column<byte[]>(type: "varbinary(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfidCards", x => x.Id);
                    table.CheckConstraint("CK_RfidCards_Status", "[Status] IN ('Active','Inactive','Suspended','Lost','Replaced','Retired') AND DATALENGTH([Identifier]) > 0");
                });

            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InstitutionalId = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Teachers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InstitutionalId = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teachers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CardAssignments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CardId = table.Column<long>(type: "bigint", nullable: false),
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    AssignedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CardAssignments", x => x.Id);
                    table.CheckConstraint("CK_CardAssignments_Dates", "[EndedUtc] IS NULL OR [EndedUtc] >= [AssignedUtc]");
                    table.ForeignKey(
                        name: "FK_CardAssignments_RfidCards_CardId",
                        column: x => x.CardId,
                        principalTable: "RfidCards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardAssignments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentEnrollments",
                columns: table => new
                {
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    CourseOfferingId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentEnrollments", x => new { x.StudentId, x.CourseOfferingId });
                    table.ForeignKey(
                        name: "FK_StudentEnrollments_CourseOfferings_CourseOfferingId",
                        column: x => x.CourseOfferingId,
                        principalTable: "CourseOfferings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentEnrollments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeachingAssignments",
                columns: table => new
                {
                    TeacherId = table.Column<long>(type: "bigint", nullable: false),
                    CourseOfferingId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingAssignments", x => new { x.TeacherId, x.CourseOfferingId });
                    table.ForeignKey(
                        name: "FK_TeachingAssignments_CourseOfferings_CourseOfferingId",
                        column: x => x.CourseOfferingId,
                        principalTable: "CourseOfferings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeachingAssignments_Teachers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassSessions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseOfferingId = table.Column<long>(type: "bigint", nullable: false),
                    TeacherId = table.Column<long>(type: "bigint", nullable: false),
                    ScheduledStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ScheduledEndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AttendanceOpensUtc = table.Column<DateTime>(type: "datetime2", nullable: false, computedColumnSql: "DATEADD(minute, -30, [ScheduledStartUtc])", stored: true),
                    AttendanceClosesUtc = table.Column<DateTime>(type: "datetime2", nullable: false, computedColumnSql: "DATEADD(minute, 30, [ScheduledStartUtc])", stored: true),
                    CancelledUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledByTeacherId = table.Column<long>(type: "bigint", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassSessions", x => x.Id);
                    table.CheckConstraint("CK_ClassSessions_Cancellation", "([CancelledUtc] IS NULL AND [CancelledByTeacherId] IS NULL AND [CancellationReason] IS NULL) OR ([CancelledUtc] IS NOT NULL AND [CancelledByTeacherId] IS NOT NULL AND [CancelledByTeacherId] = [TeacherId] AND [CancellationReason] IS NOT NULL AND LEN(TRIM([CancellationReason])) > 0)");
                    table.CheckConstraint("CK_ClassSessions_Schedule", "[ScheduledEndUtc] > [ScheduledStartUtc]");
                    table.ForeignKey(
                        name: "FK_ClassSessions_TeachingAssignments_TeacherId_CourseOfferingId",
                        columns: x => new { x.TeacherId, x.CourseOfferingId },
                        principalTable: "TeachingAssignments",
                        principalColumns: new[] { "TeacherId", "CourseOfferingId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CardAssignments_CardId",
                table: "CardAssignments",
                column: "CardId",
                unique: true,
                filter: "[EndedUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CardAssignments_StudentId",
                table: "CardAssignments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessions_CourseOfferingId_ScheduledStartUtc",
                table: "ClassSessions",
                columns: new[] { "CourseOfferingId", "ScheduledStartUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessions_TeacherId_CourseOfferingId",
                table: "ClassSessions",
                columns: new[] { "TeacherId", "CourseOfferingId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseOfferings_CourseCode_SectionCode_TermCode",
                table: "CourseOfferings",
                columns: new[] { "CourseCode", "SectionCode", "TermCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RfidCards_Identifier",
                table: "RfidCards",
                column: "Identifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentEnrollments_CourseOfferingId",
                table: "StudentEnrollments",
                column: "CourseOfferingId");

            migrationBuilder.CreateIndex(
                name: "IX_Students_InstitutionalId",
                table: "Students",
                column: "InstitutionalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_InstitutionalId",
                table: "Teachers",
                column: "InstitutionalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeachingAssignments_CourseOfferingId",
                table: "TeachingAssignments",
                column: "CourseOfferingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CardAssignments");

            migrationBuilder.DropTable(
                name: "ClassSessions");

            migrationBuilder.DropTable(
                name: "StudentEnrollments");

            migrationBuilder.DropTable(
                name: "RfidCards");

            migrationBuilder.DropTable(
                name: "TeachingAssignments");

            migrationBuilder.DropTable(
                name: "Students");

            migrationBuilder.DropTable(
                name: "CourseOfferings");

            migrationBuilder.DropTable(
                name: "Teachers");
        }
    }
}
