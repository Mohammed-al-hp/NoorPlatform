using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StudentEvaluationsSingleTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentPeriodEvaluations_EvaluationPeriods_PeriodId",
                table: "StudentPeriodEvaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentPeriodEvaluations_Students_StudentId",
                table: "StudentPeriodEvaluations");


            migrationBuilder.DropPrimaryKey(
                name: "PK_StudentPeriodEvaluations",
                table: "StudentPeriodEvaluations");

            migrationBuilder.DropIndex(
                name: "IX_PeriodEval_Period_Student",
                table: "StudentPeriodEvaluations");

            migrationBuilder.RenameTable(
                name: "StudentPeriodEvaluations",
                newName: "StudentEvaluations");

            migrationBuilder.RenameColumn(
                name: "SheikhNotes",
                table: "StudentEvaluations",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "OverallScore",
                table: "StudentEvaluations",
                newName: "Score");

            migrationBuilder.RenameColumn(
                name: "GradeLabel",
                table: "StudentEvaluations",
                newName: "Grade");

            migrationBuilder.RenameColumn(
                name: "EvaluatedByUserId",
                table: "StudentEvaluations",
                newName: "RecordedByUserId");

            migrationBuilder.RenameColumn(
                name: "EvaluatedAt",
                table: "StudentEvaluations",
                newName: "RecordedAt");

            migrationBuilder.RenameIndex(
                name: "IX_StudentPeriodEvaluations_StudentId",
                table: "StudentEvaluations",
                newName: "IX_StudentEvaluations_StudentId");

            migrationBuilder.AlterColumn<double>(
                name: "RevisionScore",
                table: "StudentEvaluations",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<double>(
                name: "ProgressScore",
                table: "StudentEvaluations",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<int>(
                name: "PeriodId",
                table: "StudentEvaluations",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<double>(
                name: "MatnScore",
                table: "StudentEvaluations",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<bool>(
                name: "IncludeAdvisoryInOverall",
                table: "StudentEvaluations",
                type: "bit",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AlterColumn<double>(
                name: "HifzScore",
                table: "StudentEvaluations",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<double>(
                name: "DressScore",
                table: "StudentEvaluations",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<double>(
                name: "AttendanceScore",
                table: "StudentEvaluations",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<double>(
                name: "Score",
                table: "StudentEvaluations",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<string>(
                name: "Grade",
                table: "StudentEvaluations",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "RecordedByUserId",
                table: "StudentEvaluations",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<DateTime>(
                name: "RecordedAt",
                table: "StudentEvaluations",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<int>(
                name: "AchievedAthmanCount",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CircleId",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Date",
                table: "StudentEvaluations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EntriesJson",
                table: "StudentEvaluations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvaluationKind",
                table: "StudentEvaluations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsCompliant",
                table: "StudentEvaluations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsLocked",
                table: "StudentEvaluations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSpecialMode",
                table: "StudentEvaluations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Month",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MosquePrayerCount",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "OnTime",
                table: "StudentEvaluations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OnTimeCount",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OverriddenAt",
                table: "StudentEvaluations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OverriddenByUserId",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ParentId",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Points",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PrayedCount",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrayedInMosque",
                table: "StudentEvaluations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reward",
                table: "StudentEvaluations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SheikhOverrideNote",
                table: "StudentEvaluations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SpecialModeNote",
                table: "StudentEvaluations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TargetAthmanCount",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Year",
                table: "StudentEvaluations",
                type: "int",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_StudentEvaluations",
                table: "StudentEvaluations",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_StudentEvaluations_ParentId",
                table: "StudentEvaluations",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentEvaluations_RecordedByUserId",
                table: "StudentEvaluations",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_Eval_CircleStar_Circle_Month",
                table: "StudentEvaluations",
                columns: new[] { "CircleId", "Date" },
                unique: true,
                filter: "[EvaluationKind] = N'CircleStar'");

            migrationBuilder.CreateIndex(
                name: "UX_Eval_Dress_Student_Date",
                table: "StudentEvaluations",
                columns: new[] { "StudentId", "Date" },
                unique: true,
                filter: "[EvaluationKind] = N'Dress'");

            migrationBuilder.CreateIndex(
                name: "UX_Eval_MonthlyTarget_Student_Month",
                table: "StudentEvaluations",
                columns: new[] { "StudentId", "Year", "Month" },
                unique: true,
                filter: "[EvaluationKind] = N'MonthlyTarget'");

            migrationBuilder.CreateIndex(
                name: "UX_Eval_ParentHome_Student_Week",
                table: "StudentEvaluations",
                columns: new[] { "StudentId", "Date" },
                unique: true,
                filter: "[EvaluationKind] = N'ParentHome'");

            migrationBuilder.CreateIndex(
                name: "UX_Eval_Period_Student",
                table: "StudentEvaluations",
                columns: new[] { "PeriodId", "StudentId" },
                unique: true,
                filter: "[EvaluationKind] = N'Period'");

            migrationBuilder.CreateIndex(
                name: "UX_Eval_Prayer_Student_Date",
                table: "StudentEvaluations",
                columns: new[] { "StudentId", "Date" },
                unique: true,
                filter: "[EvaluationKind] = N'Prayer'");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_AspNetUsers_RecordedByUserId",
                table: "StudentEvaluations",
                column: "RecordedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_Circles_CircleId",
                table: "StudentEvaluations",
                column: "CircleId",
                principalTable: "Circles",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_EvaluationPeriods_PeriodId",
                table: "StudentEvaluations",
                column: "PeriodId",
                principalTable: "EvaluationPeriods",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_Parents_ParentId",
                table: "StudentEvaluations",
                column: "ParentId",
                principalTable: "Parents",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_Students_StudentId",
                table: "StudentEvaluations",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // الجدول القديم StudentPeriodEvaluations أُعيدت تسميته، فصفوفه كلها تقييمات فترات
            migrationBuilder.Sql("UPDATE StudentEvaluations SET EvaluationKind = N'Period' WHERE EvaluationKind = N'';");

            migrationBuilder.Sql(@"
INSERT INTO StudentEvaluations (EvaluationKind, StudentId, [Date], IsCompliant, Score, Notes, RecordedByUserId)
SELECT N'Dress', StudentId, [Date], IsCompliant, ScoreOutOf10, Note, RecordedByUserId
FROM DressRecords;");

            // الصلوات الخمس لكل يوم ← عمود JSON في صف اليوم
            migrationBuilder.Sql(@"
INSERT INTO StudentEvaluations (EvaluationKind, StudentId, [Date], PrayedInMosque, OnTime, MosquePrayerCount, PrayedCount,
                                OnTimeCount, IsLocked, RecordedAt, Notes, SheikhOverrideNote, OverriddenByUserId, OverriddenAt, EntriesJson)
SELECT N'Prayer', p.StudentId, p.[Date], p.PrayedInMosque, p.OnTime, p.MosquePrayerCount, p.PrayedCount,
       p.OnTimeCount, p.IsLocked, p.SubmittedAt, p.StudentNote, p.SheikhOverrideNote, p.OverriddenByUserId, p.OverriddenAt,
       ISNULL((SELECT e.Prayer, e.Prayed, e.InMosque, e.OnTime, e.RecordedAt
               FROM PrayerEntries e
               WHERE e.PrayerDailyLogId = p.Id
               ORDER BY e.Prayer
               FOR JSON PATH), N'[]')
FROM PrayerDailyLogs p;");

            migrationBuilder.Sql(@"
INSERT INTO StudentEvaluations (EvaluationKind, StudentId, ParentId, [Date], Grade, Notes, RecordedAt)
SELECT N'ParentHome', StudentId, ParentId, WeekStartDate, Rating, Notes, SubmittedAt
FROM ParentHomeFeedbacks;");

            migrationBuilder.Sql(@"
INSERT INTO StudentEvaluations (EvaluationKind, StudentId, [Year], [Month], TargetAthmanCount, AchievedAthmanCount, Score,
                                IsSpecialMode, SpecialModeNote, Notes, RecordedByUserId, RecordedAt)
SELECT N'MonthlyTarget', StudentId, [Year], [Month], TargetAthmanCount, AchievedAthmanCount, ProgressScoreOutOf10,
       IsSpecialMode, SpecialModeNote, Notes, SetByUserId, UpdatedAt
FROM StudentMonthlyTargets;");

            migrationBuilder.Sql(@"
INSERT INTO StudentEvaluations (EvaluationKind, StudentId, CircleId, [Date], Points, Reward, RecordedByUserId, RecordedAt)
SELECT N'CircleStar', StudentId, CircleId, MonthStart, Points, Reward, AwardedByUserId, AwardedAt
FROM CircleStarAwards;");

            migrationBuilder.DropTable(
                name: "CircleStarAwards");

            migrationBuilder.DropTable(
                name: "DressRecords");

            migrationBuilder.DropTable(
                name: "ParentHomeFeedbacks");

            migrationBuilder.DropTable(
                name: "PrayerEntries");

            migrationBuilder.DropTable(
                name: "StudentMonthlyTargets");

            migrationBuilder.DropTable(
                name: "PrayerDailyLogs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_AspNetUsers_RecordedByUserId",
                table: "StudentEvaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_Circles_CircleId",
                table: "StudentEvaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_EvaluationPeriods_PeriodId",
                table: "StudentEvaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_Parents_ParentId",
                table: "StudentEvaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_Students_StudentId",
                table: "StudentEvaluations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StudentEvaluations",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "IX_StudentEvaluations_ParentId",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "IX_StudentEvaluations_RecordedByUserId",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "UX_Eval_CircleStar_Circle_Month",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "UX_Eval_Dress_Student_Date",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "UX_Eval_MonthlyTarget_Student_Month",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "UX_Eval_ParentHome_Student_Week",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "UX_Eval_Period_Student",
                table: "StudentEvaluations");

            migrationBuilder.DropIndex(
                name: "UX_Eval_Prayer_Student_Date",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "AchievedAthmanCount",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "CircleId",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "Date",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "EntriesJson",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "EvaluationKind",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "IsCompliant",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "IsLocked",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "IsSpecialMode",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "Month",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "MosquePrayerCount",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "OnTime",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "OnTimeCount",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "OverriddenAt",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "OverriddenByUserId",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "ParentId",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "Points",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "PrayedCount",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "PrayedInMosque",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "Reward",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "SheikhOverrideNote",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "SpecialModeNote",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "TargetAthmanCount",
                table: "StudentEvaluations");

            migrationBuilder.DropColumn(
                name: "Year",
                table: "StudentEvaluations");

            migrationBuilder.RenameTable(
                name: "StudentEvaluations",
                newName: "StudentPeriodEvaluations");

            migrationBuilder.RenameColumn(
                name: "Score",
                table: "StudentPeriodEvaluations",
                newName: "OverallScore");

            migrationBuilder.RenameColumn(
                name: "RecordedByUserId",
                table: "StudentPeriodEvaluations",
                newName: "EvaluatedByUserId");

            migrationBuilder.RenameColumn(
                name: "RecordedAt",
                table: "StudentPeriodEvaluations",
                newName: "EvaluatedAt");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "StudentPeriodEvaluations",
                newName: "SheikhNotes");

            migrationBuilder.RenameColumn(
                name: "Grade",
                table: "StudentPeriodEvaluations",
                newName: "GradeLabel");

            migrationBuilder.RenameIndex(
                name: "IX_StudentEvaluations_StudentId",
                table: "StudentPeriodEvaluations",
                newName: "IX_StudentPeriodEvaluations_StudentId");

            migrationBuilder.AlterColumn<double>(
                name: "RevisionScore",
                table: "StudentPeriodEvaluations",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "ProgressScore",
                table: "StudentPeriodEvaluations",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PeriodId",
                table: "StudentPeriodEvaluations",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "MatnScore",
                table: "StudentPeriodEvaluations",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IncludeAdvisoryInOverall",
                table: "StudentPeriodEvaluations",
                type: "bit",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "HifzScore",
                table: "StudentPeriodEvaluations",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "DressScore",
                table: "StudentPeriodEvaluations",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "AttendanceScore",
                table: "StudentPeriodEvaluations",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "OverallScore",
                table: "StudentPeriodEvaluations",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "EvaluatedByUserId",
                table: "StudentPeriodEvaluations",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "EvaluatedAt",
                table: "StudentPeriodEvaluations",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "GradeLabel",
                table: "StudentPeriodEvaluations",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_StudentPeriodEvaluations",
                table: "StudentPeriodEvaluations",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "CircleStarAwards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AwardedByUserId = table.Column<int>(type: "int", nullable: false),
                    CircleId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AwardedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MonthStart = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Points = table.Column<int>(type: "int", nullable: false),
                    Reward = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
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

            migrationBuilder.CreateTable(
                name: "DressRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsCompliant = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: false),
                    ScoreOutOf10 = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DressRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DressRecords_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ParentHomeFeedbacks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Rating = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WeekStartDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParentHomeFeedbacks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ParentHomeFeedbacks_Parents_ParentId",
                        column: x => x.ParentId,
                        principalTable: "Parents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParentHomeFeedbacks_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrayerDailyLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsLocked = table.Column<bool>(type: "bit", nullable: false),
                    MosquePrayerCount = table.Column<int>(type: "int", nullable: false),
                    OnTime = table.Column<bool>(type: "bit", nullable: false),
                    OnTimeCount = table.Column<int>(type: "int", nullable: true),
                    OverriddenAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OverriddenByUserId = table.Column<int>(type: "int", nullable: true),
                    PrayedCount = table.Column<int>(type: "int", nullable: true),
                    PrayedInMosque = table.Column<bool>(type: "bit", nullable: false),
                    SheikhOverrideNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StudentNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerDailyLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrayerDailyLogs_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentMonthlyTargets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AchievedAthmanCount = table.Column<int>(type: "int", nullable: false),
                    IsSpecialMode = table.Column<bool>(type: "bit", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProgressScoreOutOf10 = table.Column<double>(type: "float", nullable: false),
                    SetByUserId = table.Column<int>(type: "int", nullable: true),
                    SpecialModeNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TargetAthmanCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentMonthlyTargets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentMonthlyTargets_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrayerEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PrayerDailyLogId = table.Column<int>(type: "int", nullable: false),
                    InMosque = table.Column<bool>(type: "bit", nullable: false),
                    OnTime = table.Column<bool>(type: "bit", nullable: false),
                    Prayed = table.Column<bool>(type: "bit", nullable: false),
                    Prayer = table.Column<int>(type: "int", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrayerEntries_PrayerDailyLogs_PrayerDailyLogId",
                        column: x => x.PrayerDailyLogId,
                        principalTable: "PrayerDailyLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodEval_Period_Student",
                table: "StudentPeriodEvaluations",
                columns: new[] { "PeriodId", "StudentId" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_Dress_Student_Date",
                table: "DressRecords",
                columns: new[] { "StudentId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParentHome_Student_Week",
                table: "ParentHomeFeedbacks",
                columns: new[] { "StudentId", "WeekStartDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParentHomeFeedbacks_ParentId",
                table: "ParentHomeFeedbacks",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_Prayer_Student_Date",
                table: "PrayerDailyLogs",
                columns: new[] { "StudentId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrayerEntry_Log_Prayer",
                table: "PrayerEntries",
                columns: new[] { "PrayerDailyLogId", "Prayer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MonthlyTarget_Student_YearMonth",
                table: "StudentMonthlyTargets",
                columns: new[] { "StudentId", "Year", "Month" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_StudentPeriodEvaluations_EvaluationPeriods_PeriodId",
                table: "StudentPeriodEvaluations",
                column: "PeriodId",
                principalTable: "EvaluationPeriods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StudentPeriodEvaluations_Students_StudentId",
                table: "StudentPeriodEvaluations",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
