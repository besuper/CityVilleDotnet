using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216183150_AddQuestExtraData : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "QuestExtraData",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Key = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                SubKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Value = table.Column<long>(type: "bigint", nullable: false),
                QuestId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_QuestExtraData", x => x.Id);
                table.ForeignKey(
                    name: "FK_QuestExtraData_Quest_QuestId",
                    column: x => x.QuestId,
                    principalTable: "Quest",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_QuestExtraData_QuestId_Key_SubKey",
            table: "QuestExtraData",
            columns: new[] { "QuestId", "Key", "SubKey" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "QuestExtraData");
    }
}
