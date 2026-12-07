using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CircleEnrollmentsIntoCircles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Time",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Location",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<bool>(
                name: "IsExtra",
                table: "Circles",
                type: "bit",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AlterColumn<string>(
                name: "Icon",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "CircleId",
                table: "Circles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EnrolledAt",
                table: "Circles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RowType",
                table: "Circles",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "Circles",
                type: "int",
                nullable: true);

            // الحلقات الموجودة صفوف من نوع Circle، وكل تسجيل في حلقة إضافية صف من نوع Enrollment
            migrationBuilder.Sql(@"
UPDATE Circles SET RowType = N'Circle' WHERE RowType = N'';
INSERT INTO Circles (RowType, CircleId, StudentId, EnrolledAt)
SELECT N'Enrollment', CircleId, StudentId, EnrolledAt FROM CircleEnrollments;");

            migrationBuilder.DropTable(
                name: "CircleEnrollments");

            migrationBuilder.CreateIndex(
                name: "IX_CircleEnrollment_Circle_Student",
                table: "Circles",
                columns: new[] { "CircleId", "StudentId" },
                unique: true,
                filter: "[RowType] = N'Enrollment'");

            migrationBuilder.CreateIndex(
                name: "IX_Circles_StudentId",
                table: "Circles",
                column: "StudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Circles_Circles_CircleId",
                table: "Circles",
                column: "CircleId",
                principalTable: "Circles",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Circles_Students_StudentId",
                table: "Circles",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Circles_Circles_CircleId",
                table: "Circles");

            migrationBuilder.DropForeignKey(
                name: "FK_Circles_Students_StudentId",
                table: "Circles");

            migrationBuilder.DropIndex(
                name: "IX_CircleEnrollment_Circle_Student",
                table: "Circles");

            migrationBuilder.DropIndex(
                name: "IX_Circles_StudentId",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "CircleId",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "EnrolledAt",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "RowType",
                table: "Circles");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "Circles");

            migrationBuilder.AlterColumn<string>(
                name: "Time",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Location",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsExtra",
                table: "Circles",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Icon",
                table: "Circles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "CircleEnrollments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CircleId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    EnrolledAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CircleEnrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CircleEnrollments_Circles_CircleId",
                        column: x => x.CircleId,
                        principalTable: "Circles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CircleEnrollments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CircleEnrollment_Circle_Student",
                table: "CircleEnrollments",
                columns: new[] { "CircleId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CircleEnrollments_StudentId",
                table: "CircleEnrollments",
                column: "StudentId");
        }
    }
}
