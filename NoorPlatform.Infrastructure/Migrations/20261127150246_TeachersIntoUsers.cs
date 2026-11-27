using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TeachersIntoUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Circles_Teachers_TeacherId",
                table: "Circles");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Teachers_RecipientTeacherId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Teachers_TeacherId",
                table: "Notifications");

            migrationBuilder.AddColumn<double>(
                name: "AverageRating",
                table: "AspNetUsers",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "AspNetUsers",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Qualification",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);

            // المحفّظ صار حسابه نفسه: بياناته تنتقل إلى AspNetUsers، وكل TeacherId يصبح رقم المستخدم
            migrationBuilder.Sql(@"
UPDATE u SET Qualification = t.Qualification, BirthDate = t.BirthDate, AverageRating = t.AverageRating,
             IsArchived = CASE WHEN t.IsDeleted = 1 THEN 1 ELSE u.IsArchived END
FROM AspNetUsers u JOIN Teachers t ON t.UserId = u.Id;

UPDATE c SET TeacherId = t.UserId FROM Circles c JOIN Teachers t ON t.Id = c.TeacherId;
UPDATE m SET RecipientTeacherId = t.UserId FROM Messages m JOIN Teachers t ON t.Id = m.RecipientTeacherId;
UPDATE n SET TeacherId = t.UserId FROM Notifications n JOIN Teachers t ON t.Id = n.TeacherId;

-- حسابات بدور محفّظ لم يكن لها صف في Teachers لم تكن تظهر في قوائم المحفّظين: تبقى كذلك (مؤرشفة)
UPDATE AspNetUsers SET IsArchived = 1
WHERE Role = 1 AND Id NOT IN (SELECT UserId FROM Teachers);");

            migrationBuilder.DropTable(
                name: "Teachers");

            migrationBuilder.AddForeignKey(
                name: "FK_Circles_AspNetUsers_TeacherId",
                table: "Circles",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_AspNetUsers_RecipientTeacherId",
                table: "Messages",
                column: "RecipientTeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_AspNetUsers_TeacherId",
                table: "Notifications",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Circles_AspNetUsers_TeacherId",
                table: "Circles");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_AspNetUsers_RecipientTeacherId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_AspNetUsers_TeacherId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "AverageRating",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Qualification",
                table: "AspNetUsers");

            migrationBuilder.CreateTable(
                name: "Teachers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    AverageRating = table.Column<double>(type: "float", nullable: false),
                    BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    Qualification = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teachers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Teachers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_UserId",
                table: "Teachers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Circles_Teachers_TeacherId",
                table: "Circles",
                column: "TeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Teachers_RecipientTeacherId",
                table: "Messages",
                column: "RecipientTeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Teachers_TeacherId",
                table: "Notifications",
                column: "TeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
