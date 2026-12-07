using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EvaluationPeriodsIntoEvaluations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_EvaluationPeriods_PeriodId",
                table: "StudentEvaluations");

            migrationBuilder.AlterColumn<int>(
                name: "StudentId",
                table: "StudentEvaluations",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<DateTime>(
                name: "EndDate",
                table: "StudentEvaluations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "StudentEvaluations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            // كل فترة ← صف PeriodDefinition في جدول التقييمات، ثم تُحوَّل إشارات تقييمات الطلاب إلى أرقامها الجديدة
            migrationBuilder.Sql(@"
DECLARE @map TABLE (OldId int, NewId int);
MERGE INTO StudentEvaluations AS t
USING EvaluationPeriods AS s ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (EvaluationKind, Name, [Date], EndDate, CircleId, Notes, RecordedAt)
    VALUES (N'PeriodDefinition', s.Name, s.StartDate, s.EndDate, s.CircleId, s.Notes, s.CreatedAt)
OUTPUT s.Id, inserted.Id INTO @map (OldId, NewId);
UPDATE e SET PeriodId = m.NewId
FROM StudentEvaluations e JOIN @map m ON e.PeriodId = m.OldId
WHERE e.EvaluationKind = N'Period';");

            migrationBuilder.DropTable(
                name: "EvaluationPeriods");

            migrationBuilder.CreateIndex(
                name: "IX_StudentEvaluations_CircleId",
                table: "StudentEvaluations",
                column: "CircleId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_StudentEvaluations_PeriodId",
                table: "StudentEvaluations",
                column: "PeriodId",
                principalTable: "StudentEvaluations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_StudentEvaluations_PeriodId",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "IX_StudentEvaluations_CircleId",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "StudentEvaluations");

            migrationBuilder.AlterColumn<int>(
                name: "StudentId",
                table: "StudentEvaluations",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "EvaluationPeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CircleId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluationPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvaluationPeriods_Circles_CircleId",
                        column: x => x.CircleId,
                        principalTable: "Circles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvaluationPeriods_CircleId",
                table: "EvaluationPeriods",
                column: "CircleId");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_EvaluationPeriods_PeriodId",
                table: "StudentEvaluations",
                column: "PeriodId",
                principalTable: "EvaluationPeriods",
                principalColumn: "Id");
        }
    }
}
