using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UniPass.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Stage4Attendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttendanceAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    SessionId = table.Column<long>(type: "bigint", nullable: false),
                    AssignmentId = table.Column<long>(type: "bigint", nullable: false),
                    ReaderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CameraId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferenceRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    State = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceAttempts", x => x.Id);
                    table.UniqueConstraint("AK_AttendanceAttempts_Id_StudentId_SessionId", x => new { x.Id, x.StudentId, x.SessionId });
                    table.CheckConstraint("CK_Attempt_Validity", "[ExpiresUtc] > [StartedUtc] AND [ReaderId] <> [CameraId] AND [Source]='DEMO MODE' AND [State] IN ('Pending','Processing','Mismatch','Unavailable','Expired','Denied','Verified')");
                    table.ForeignKey(
                        name: "FK_AttendanceAttempts_CardAssignments_AssignmentId",
                        column: x => x.AssignmentId,
                        principalTable: "CardAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAttempts_ClassSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "ClassSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAttempts_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAttempts_TrustedDevices_CameraId",
                        column: x => x.CameraId,
                        principalTable: "TrustedDevices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceAttempts_TrustedDevices_ReaderId",
                        column: x => x.ReaderId,
                        principalTable: "TrustedDevices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FaceReferences",
                columns: table => new
                {
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProtectedFeature = table.Column<byte[]>(type: "varbinary(4096)", maxLength: 4096, nullable: false),
                    ConsentUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClerkId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaceReferences", x => x.StudentId);
                    table.ForeignKey(
                        name: "FK_FaceReferences_AspNetUsers_ClerkId",
                        column: x => x.ClerkId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaceReferences_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    SessionId = table.Column<long>(type: "bigint", nullable: false),
                    RecordedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecords", x => x.Id);
                    table.CheckConstraint("CK_Attendance_Status", "[Status] BETWEEN 0 AND 4");
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_AttendanceAttempts_AttemptId_StudentId_SessionId",
                        columns: x => new { x.AttemptId, x.StudentId, x.SessionId },
                        principalTable: "AttendanceAttempts",
                        principalColumns: new[] { "Id", "StudentId", "SessionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceCorrections",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Previous = table.Column<int>(type: "int", nullable: false),
                    Current = table.Column<int>(type: "int", nullable: false),
                    ChangedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceCorrections", x => x.Id);
                    table.CheckConstraint("CK_Correction_Reason", "LEN(TRIM([Reason])) > 0 AND [Previous] <> [Current] AND [Previous] BETWEEN 0 AND 4 AND [Current] BETWEEN 0 AND 4");
                    table.ForeignKey(
                        name: "FK_AttendanceCorrections_AttendanceRecords_RecordId",
                        column: x => x.RecordId,
                        principalTable: "AttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrections_Teachers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "Teachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceNotices",
                columns: table => new
                {
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceNotices", x => x.RecordId);
                    table.ForeignKey(
                        name: "FK_AttendanceNotices_AttendanceRecords_RecordId",
                        column: x => x.RecordId,
                        principalTable: "AttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAttempts_AssignmentId",
                table: "AttendanceAttempts",
                column: "AssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAttempts_CameraId",
                table: "AttendanceAttempts",
                column: "CameraId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAttempts_ReaderId",
                table: "AttendanceAttempts",
                column: "ReaderId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAttempts_SessionId",
                table: "AttendanceAttempts",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAttempts_StudentId_SessionId_State",
                table: "AttendanceAttempts",
                columns: new[] { "StudentId", "SessionId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrections_RecordId",
                table: "AttendanceCorrections",
                column: "RecordId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrections_TeacherId",
                table: "AttendanceCorrections",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_AttemptId_StudentId_SessionId",
                table: "AttendanceRecords",
                columns: new[] { "AttemptId", "StudentId", "SessionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_StudentId_SessionId",
                table: "AttendanceRecords",
                columns: new[] { "StudentId", "SessionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FaceReferences_ClerkId",
                table: "FaceReferences",
                column: "ClerkId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceCorrections");

            migrationBuilder.DropTable(
                name: "AttendanceNotices");

            migrationBuilder.DropTable(
                name: "FaceReferences");

            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "AttendanceAttempts");
        }
    }
}
