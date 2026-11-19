using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WeeklyStarsAndLeaveRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "Messages",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "General");

            migrationBuilder.AddColumn<DateTime>(
                name: "LeaveDate",
                table: "Messages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LeaveDecidedAt",
                table: "Messages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeaveStatus",
                table: "Messages",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "Messages",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WeeklyStarAwards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CircleId = table.Column<int>(type: "int", nullable: false),
                    WeekStart = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    WeekPoints = table.Column<int>(type: "int", nullable: false),
                    Reward = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AwardedByUserId = table.Column<int>(type: "int", nullable: false),
                    AwardedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklyStarAwards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WeeklyStarAwards_AspNetUsers_AwardedByUserId",
                        column: x => x.AwardedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WeeklyStarAwards_Circles_CircleId",
                        column: x => x.CircleId,
                        principalTable: "Circles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WeeklyStarAwards_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Messages_StudentId",
                table: "Messages",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_WeeklyStarAward_Student",
                table: "WeeklyStarAwards",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_WeeklyStarAwards_AwardedByUserId",
                table: "WeeklyStarAwards",
                column: "AwardedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_WeeklyStarAward_Circle_Week",
                table: "WeeklyStarAwards",
                columns: new[] { "CircleId", "WeekStart" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Students_StudentId",
                table: "Messages",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Students_StudentId",
                table: "Messages");

            migrationBuilder.DropTable(
                name: "WeeklyStarAwards");

            migrationBuilder.DropIndex(
                name: "IX_Messages_StudentId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "LeaveDate",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "LeaveDecidedAt",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "LeaveStatus",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "Messages");
        }
    }
}
