using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoorPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ParentsIntoUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinancialTransactions_Parents_ParentId",
                table: "FinancialTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_Parents_ParentId",
                table: "StudentEvaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_Students_Parents_ParentId",
                table: "Students");

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // ولي الأمر صار حسابه نفسه: كل ParentId كان رقم صف في Parents ويصبح رقم المستخدم
            migrationBuilder.Sql(@"
UPDATE s SET ParentId = p.UserId FROM Students s JOIN Parents p ON p.Id = s.ParentId;
UPDATE f SET ParentId = p.UserId FROM FinancialTransactions f JOIN Parents p ON p.Id = f.ParentId;
UPDATE e SET ParentId = p.UserId FROM StudentEvaluations e JOIN Parents p ON p.Id = e.ParentId;

-- الأرشفة ورقم التواصل ينتقلان إلى الحساب
UPDATE u SET IsArchived = p.IsDeleted,
             PhoneNumber = CASE WHEN u.PhoneNumber IS NULL OR u.PhoneNumber = N'' THEN NULLIF(p.Phone, N'') ELSE u.PhoneNumber END
FROM AspNetUsers u JOIN Parents p ON p.UserId = u.Id;");

            migrationBuilder.DropTable(
                name: "Parents");

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialTransactions_AspNetUsers_ParentId",
                table: "FinancialTransactions",
                column: "ParentId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_AspNetUsers_ParentId",
                table: "StudentEvaluations",
                column: "ParentId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Students_AspNetUsers_ParentId",
                table: "Students",
                column: "ParentId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinancialTransactions_AspNetUsers_ParentId",
                table: "FinancialTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_StudentEvaluations_AspNetUsers_ParentId",
                table: "StudentEvaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_Students_AspNetUsers_ParentId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "AspNetUsers");

            migrationBuilder.CreateTable(
                name: "Parents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Parents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Parents_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Parents_UserId",
                table: "Parents",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialTransactions_Parents_ParentId",
                table: "FinancialTransactions",
                column: "ParentId",
                principalTable: "Parents",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StudentEvaluations_Parents_ParentId",
                table: "StudentEvaluations",
                column: "ParentId",
                principalTable: "Parents",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Students_Parents_ParentId",
                table: "Students",
                column: "ParentId",
                principalTable: "Parents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
