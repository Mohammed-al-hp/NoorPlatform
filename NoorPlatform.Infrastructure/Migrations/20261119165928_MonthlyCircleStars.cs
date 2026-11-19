using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MonthlyCircleStars : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // التكريم أصبح شهرياً بدل أسبوعي: تكريمات الأسابيع لا تقابل شهراً بعينه
            // (وكانت بيانات تجربة فقط)، لذلك يُحذف الجدول القديم ويُنشأ الجدول الشهري.
            migrationBuilder.DropTable(
                name: "WeeklyStarAwards");

            migrationBuilder.CreateTable(
                name: "CircleStarAwards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CircleId = table.Column<int>(type: "int", nullable: false),
                    MonthStart = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Points = table.Column<int>(type: "int", nullable: false),
                    Reward = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AwardedByUserId = table.Column<int>(type: "int", nullable: false),
                    AwardedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CircleStarAwards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CircleStarAwards_AspNetUsers_AwardedByUserId",
                        column: x => x.AwardedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CircleStarAwards_Circles_CircleId",
                        column: x => x.CircleId,
                        principalTable: "Circles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CircleStarAwards_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CircleStarAward_Student",
                table: "CircleStarAwards",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_CircleStarAwards_AwardedByUserId",
                table: "CircleStarAwards",
                column: "AwardedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_CircleStarAward_Circle_Month",
                table: "CircleStarAwards",
                columns: new[] { "CircleId", "MonthStart" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CircleStarAwards");

            migrationBuilder.CreateTable(
                name: "WeeklyStarAwards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AwardedByUserId = table.Column<int>(type: "int", nullable: false),
                    CircleId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AwardedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reward = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    WeekPoints = table.Column<int>(type: "int", nullable: false),
                    WeekStart = table.Column<DateTime>(type: "datetime2", nullable: false)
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
        }
    }
}
