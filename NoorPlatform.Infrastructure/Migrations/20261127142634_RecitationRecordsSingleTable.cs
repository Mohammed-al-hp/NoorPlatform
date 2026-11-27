using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecitationRecordsSingleTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Verses",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "VerseCount",
                table: "HifzRecords",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                table: "HifzRecords",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "SurahName",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "StartVerseText",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "PointsAwarded",
                table: "HifzRecords",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Evaluation",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "EndVerseText",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "CircleId",
                table: "HifzRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "HifzRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsConsideredMemorized",
                table: "HifzRecords",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "HifzRecords",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MatnName",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxOpeningsBeforeFail",
                table: "HifzRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "OverallPercent",
                table: "HifzRecords",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Portion",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QuestionsJson",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecordKind",
                table: "HifzRecords",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "RecordedByUserId",
                table: "HifzRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScopeLabel",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HifzRecords_CircleId",
                table: "HifzRecords",
                column: "CircleId");

            migrationBuilder.AddForeignKey(
                name: "FK_HifzRecords_Circles_CircleId",
                table: "HifzRecords",
                column: "CircleId",
                principalTable: "Circles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // السجلات الموجودة كلها حفظ/مراجعة قرآن
            migrationBuilder.Sql("UPDATE HifzRecords SET RecordKind = N'Hifz' WHERE RecordKind = N'';");

            // المتون ← صفوف من نوع Matn (النوع كان نصاً «Memorization/Revision» وصار رقماً كالحفظ)
            migrationBuilder.Sql(@"
INSERT INTO HifzRecords (RecordKind, StudentId, [Date], MatnName, Portion, [Type], Evaluation, Notes, RecordedByUserId, PointsAwarded)
SELECT N'Matn', StudentId, [Date], MatnName, Portion,
       CASE WHEN [Type] = N'Revision' THEN 1 ELSE 0 END,
       Evaluation, Notes, RecordedByUserId, PointsAwarded
FROM MatnRecords;");

            // الاختبارات الشفوية ← صفوف من نوع OralExam، وأسئلتها عمود JSON في الصف نفسه
            migrationBuilder.Sql(@"
INSERT INTO HifzRecords (RecordKind, StudentId, [Date], CircleId, Kind, ScopeLabel, Notes, MaxOpeningsBeforeFail,
                         OverallPercent, Evaluation, IsConsideredMemorized, RecordedByUserId, CreatedAt, QuestionsJson)
SELECT N'OralExam', s.StudentId, s.[Date], s.CircleId, s.Kind, s.ScopeLabel, s.Notes, s.MaxOpeningsBeforeFail,
       s.OverallPercent, s.OverallGrade, s.IsConsideredMemorized, s.RecordedByUserId, s.CreatedAt,
       ISNULL((SELECT q.OrderIndex, q.Label, q.HesitationCount, q.AlertCount, q.OpeningCount,
                      q.ScorePercent, q.Impression, q.IsPassed, q.IsCancelled
               FROM OralExamQuestions q
               WHERE q.SessionId = s.Id
               ORDER BY q.OrderIndex
               FOR JSON PATH), N'[]')
FROM OralExamSessions s;");

            migrationBuilder.DropTable(
                name: "MatnRecords");

            migrationBuilder.DropTable(
                name: "OralExamQuestions");

            migrationBuilder.DropTable(
                name: "OralExamSessions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HifzRecords_Circles_CircleId",
                table: "HifzRecords");

            migrationBuilder.DropIndex(
                name: "IX_HifzRecords_CircleId",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "CircleId",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "IsConsideredMemorized",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "MatnName",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "MaxOpeningsBeforeFail",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "OverallPercent",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "Portion",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "QuestionsJson",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "RecordKind",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "RecordedByUserId",
                table: "HifzRecords");

            migrationBuilder.DropColumn(
                name: "ScopeLabel",
                table: "HifzRecords");

            migrationBuilder.AlterColumn<string>(
                name: "Verses",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "VerseCount",
                table: "HifzRecords",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                table: "HifzRecords",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "SurahName",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "StartVerseText",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PointsAwarded",
                table: "HifzRecords",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Evaluation",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EndVerseText",
                table: "HifzRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "MatnRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Evaluation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MatnName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PointsAwarded = table.Column<int>(type: "int", nullable: false),
                    Portion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatnRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MatnRecords_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OralExamSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CircleId = table.Column<int>(type: "int", nullable: true),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsConsideredMemorized = table.Column<bool>(type: "bit", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaxOpeningsBeforeFail = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OverallGrade = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OverallPercent = table.Column<double>(type: "float", nullable: false),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: false),
                    ScopeLabel = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OralExamSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OralExamSessions_Circles_CircleId",
                        column: x => x.CircleId,
                        principalTable: "Circles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_OralExamSessions_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OralExamQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    AlertCount = table.Column<int>(type: "int", nullable: false),
                    HesitationCount = table.Column<int>(type: "int", nullable: false),
                    Impression = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsCancelled = table.Column<bool>(type: "bit", nullable: false),
                    IsPassed = table.Column<bool>(type: "bit", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OpeningCount = table.Column<int>(type: "int", nullable: false),
                    OrderIndex = table.Column<int>(type: "int", nullable: false),
                    ScorePercent = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OralExamQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OralExamQuestions_OralExamSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "OralExamSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatnRecords_StudentId",
                table: "MatnRecords",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_OralExamQuestions_SessionId",
                table: "OralExamQuestions",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_OralExam_Student_Date",
                table: "OralExamSessions",
                columns: new[] { "StudentId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_OralExamSessions_CircleId",
                table: "OralExamSessions",
                column: "CircleId");
        }
    }
}
