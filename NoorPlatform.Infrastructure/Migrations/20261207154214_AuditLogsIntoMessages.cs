using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AuditLogsIntoMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActorId",
                table: "Messages",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EntityId",
                table: "Messages",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EntityName",
                table: "Messages",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NewValues",
                table: "Messages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OldValues",
                table: "Messages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_Audit_Kind_Created",
                table: "Messages",
                columns: new[] { "Kind", "CreatedAt" });

            // سجل التدقيق ونشاطات لوحة التحكم ← صفوف Audit في جدول التواصل والسجلات (بترتيبها الزمني)
            migrationBuilder.Sql(@"
INSERT INTO Messages (EntryType, ActorId, Kind, EntityName, EntityId, OldValues, NewValues, CreatedAt)
SELECT N'Audit', UserId, [Action], EntityName, EntityId, OldValues, NewValues, [Timestamp]
FROM AuditLogs
ORDER BY [Timestamp];");

            migrationBuilder.DropTable(
                name: "AuditLogs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Messages_Audit_Kind_Created",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ActorId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "EntityId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "EntityName",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "NewValues",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "OldValues",
                table: "Messages");

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_Action_Timestamp",
                table: "AuditLogs",
                columns: new[] { "Action", "Timestamp" });
        }
    }
}
