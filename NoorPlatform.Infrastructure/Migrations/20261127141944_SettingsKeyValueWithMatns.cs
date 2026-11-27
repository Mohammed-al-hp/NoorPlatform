using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SettingsKeyValueWithMatns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Settings",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Key);
                });

            // صف الإعدادات القديم (عمود لكل إعداد) ← صف لكل إعداد (مفتاح/قيمة)
            migrationBuilder.Sql(@"
INSERT INTO Settings ([Key], [Value], UpdatedAt)
SELECT v.[Key], v.[Value], s.UpdatedAt
FROM (SELECT TOP 1 * FROM PlatformSettings ORDER BY Id) s
CROSS APPLY (VALUES
    (N'CenterName', ISNULL([CenterName], N'')),
    (N'ContactPhone', ISNULL([ContactPhone], N'')),
    (N'Address', ISNULL([Address], N'')),
    (N'WorkDays', ISNULL([WorkDays], N'')),
    (N'WorkStartTime', ISNULL([WorkStartTime], N'')),
    (N'WorkEndTime', ISNULL([WorkEndTime], N'')),
    (N'DefaultMonthlyFee', CONVERT(nvarchar(64), [DefaultMonthlyFee])),
    (N'Currency', ISNULL([Currency], N'')),
    (N'OralMaxOpeningsBeforeFail', CONVERT(nvarchar(64), [OralMaxOpeningsBeforeFail])),
    (N'OralAlertPenalty', CONVERT(nvarchar(64), [OralAlertPenalty], 3)),
    (N'OralOpeningPenalty', CONVERT(nvarchar(64), [OralOpeningPenalty], 3)),
    (N'OralHesitationPenalty', CONVERT(nvarchar(64), [OralHesitationPenalty], 3)),
    (N'DefaultMonthlyAthmanTarget', CONVERT(nvarchar(64), [DefaultMonthlyAthmanTarget])),
    (N'ProgressThreshold10', CONVERT(nvarchar(64), [ProgressThreshold10], 3)),
    (N'ProgressThreshold9', CONVERT(nvarchar(64), [ProgressThreshold9], 3)),
    (N'ProgressThreshold8', CONVERT(nvarchar(64), [ProgressThreshold8], 3)),
    (N'ProgressThreshold6', CONVERT(nvarchar(64), [ProgressThreshold6], 3)),
    (N'ProgressThreshold4', CONVERT(nvarchar(64), [ProgressThreshold4], 3)),
    (N'WeightAttendance', CONVERT(nvarchar(64), [WeightAttendance], 3)),
    (N'WeightHifz', CONVERT(nvarchar(64), [WeightHifz], 3)),
    (N'WeightRevision', CONVERT(nvarchar(64), [WeightRevision], 3)),
    (N'WeightProgress', CONVERT(nvarchar(64), [WeightProgress], 3)),
    (N'WeightMatn', CONVERT(nvarchar(64), [WeightMatn], 3)),
    (N'WeightDress', CONVERT(nvarchar(64), [WeightDress], 3)),
    (N'EvaluationsVisibleToStudentsAndParents', CASE WHEN [EvaluationsVisibleToStudentsAndParents] = 1 THEN N'true' ELSE N'false' END),
    (N'PointsAttendancePresent', CONVERT(nvarchar(64), [PointsAttendancePresent])),
    (N'PointsAttendanceLate', CONVERT(nvarchar(64), [PointsAttendanceLate])),
    (N'PointsAttendanceExcused', CONVERT(nvarchar(64), [PointsAttendanceExcused])),
    (N'PointsAttendanceUnexcused', CONVERT(nvarchar(64), [PointsAttendanceUnexcused])),
    (N'PointsHifzMemorization', CONVERT(nvarchar(64), [PointsHifzMemorization])),
    (N'PointsHifzMemVeryGood', CONVERT(nvarchar(64), [PointsHifzMemVeryGood])),
    (N'PointsHifzMemGood', CONVERT(nvarchar(64), [PointsHifzMemGood])),
    (N'PointsHifzRevision', CONVERT(nvarchar(64), [PointsHifzRevision])),
    (N'PointsHifzRevVeryGood', CONVERT(nvarchar(64), [PointsHifzRevVeryGood])),
    (N'PointsHifzRevGood', CONVERT(nvarchar(64), [PointsHifzRevGood])),
    (N'PointsHifzRevAcceptable', CONVERT(nvarchar(64), [PointsHifzRevAcceptable])),
    (N'PointsMatnMemorization', CONVERT(nvarchar(64), [PointsMatnMemorization])),
    (N'EnableMatn', CASE WHEN [EnableMatn] = 1 THEN N'true' ELSE N'false' END),
    (N'EnableDress', CASE WHEN [EnableDress] = 1 THEN N'true' ELSE N'false' END),
    (N'EnablePrayer', CASE WHEN [EnablePrayer] = 1 THEN N'true' ELSE N'false' END),
    (N'EnableParentHome', CASE WHEN [EnableParentHome] = 1 THEN N'true' ELSE N'false' END),
    (N'HifzRatingTargetAge5To7', CONVERT(nvarchar(64), [HifzRatingTargetAge5To7])),
    (N'HifzRatingTargetAge8To10', CONVERT(nvarchar(64), [HifzRatingTargetAge8To10])),
    (N'HifzRatingTargetAge11Plus', CONVERT(nvarchar(64), [HifzRatingTargetAge11Plus])),
    (N'HifzRatingPassingEvaluations', ISNULL([HifzRatingPassingEvaluations], N'')),
    (N'OtpChannel', ISNULL([OtpChannel], N'')),
    (N'StudentRemindersEnabled', CASE WHEN [StudentRemindersEnabled] = 1 THEN N'true' ELSE N'false' END)

) v([Key], [Value]);");

            // قائمة المتون ← إعداد واحد بصيغة JSON (بنفس المعرّفات حتى لا تتغير الواجهات)
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM Matns)
INSERT INTO Settings ([Key], [Value], UpdatedAt)
SELECT N'Matns',
       (SELECT Id, Name, IsActive, CreatedAt FROM Matns ORDER BY Id FOR JSON PATH),
       SYSUTCDATETIME();");

            migrationBuilder.DropTable(
                name: "Matns");

            migrationBuilder.DropTable(
                name: "PlatformSettings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Settings");

            migrationBuilder.CreateTable(
                name: "Matns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Matns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlatformSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Address = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CenterName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ContactPhone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultMonthlyAthmanTarget = table.Column<int>(type: "int", nullable: false),
                    DefaultMonthlyFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EnableDress = table.Column<bool>(type: "bit", nullable: false),
                    EnableMatn = table.Column<bool>(type: "bit", nullable: false),
                    EnableParentHome = table.Column<bool>(type: "bit", nullable: false),
                    EnablePrayer = table.Column<bool>(type: "bit", nullable: false),
                    EvaluationsVisibleToStudentsAndParents = table.Column<bool>(type: "bit", nullable: false),
                    HifzRatingPassingEvaluations = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HifzRatingTargetAge11Plus = table.Column<int>(type: "int", nullable: false),
                    HifzRatingTargetAge5To7 = table.Column<int>(type: "int", nullable: false),
                    HifzRatingTargetAge8To10 = table.Column<int>(type: "int", nullable: false),
                    OralAlertPenalty = table.Column<double>(type: "float", nullable: false),
                    OralHesitationPenalty = table.Column<double>(type: "float", nullable: false),
                    OralMaxOpeningsBeforeFail = table.Column<int>(type: "int", nullable: false),
                    OralOpeningPenalty = table.Column<double>(type: "float", nullable: false),
                    OtpChannel = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    PointsAttendanceExcused = table.Column<int>(type: "int", nullable: false),
                    PointsAttendanceLate = table.Column<int>(type: "int", nullable: false),
                    PointsAttendancePresent = table.Column<int>(type: "int", nullable: false),
                    PointsAttendanceUnexcused = table.Column<int>(type: "int", nullable: false),
                    PointsHifzMemGood = table.Column<int>(type: "int", nullable: false),
                    PointsHifzMemVeryGood = table.Column<int>(type: "int", nullable: false),
                    PointsHifzMemorization = table.Column<int>(type: "int", nullable: false),
                    PointsHifzRevAcceptable = table.Column<int>(type: "int", nullable: false),
                    PointsHifzRevGood = table.Column<int>(type: "int", nullable: false),
                    PointsHifzRevVeryGood = table.Column<int>(type: "int", nullable: false),
                    PointsHifzRevision = table.Column<int>(type: "int", nullable: false),
                    PointsMatnMemorization = table.Column<int>(type: "int", nullable: false),
                    ProgressThreshold10 = table.Column<double>(type: "float", nullable: false),
                    ProgressThreshold4 = table.Column<double>(type: "float", nullable: false),
                    ProgressThreshold6 = table.Column<double>(type: "float", nullable: false),
                    ProgressThreshold8 = table.Column<double>(type: "float", nullable: false),
                    ProgressThreshold9 = table.Column<double>(type: "float", nullable: false),
                    StudentRemindersEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WeightAttendance = table.Column<double>(type: "float", nullable: false),
                    WeightDress = table.Column<double>(type: "float", nullable: false),
                    WeightHifz = table.Column<double>(type: "float", nullable: false),
                    WeightMatn = table.Column<double>(type: "float", nullable: false),
                    WeightProgress = table.Column<double>(type: "float", nullable: false),
                    WeightRevision = table.Column<double>(type: "float", nullable: false),
                    WorkDays = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WorkEndTime = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WorkStartTime = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformSettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Matn_Name",
                table: "Matns",
                column: "Name",
                unique: true);
        }
    }
}
