using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227131643_AddTravelers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "HelperClick",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FriendSnuid = table.Column<int>(type: "int", nullable: false),
                ContractName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ClickedAt = table.Column<long>(type: "bigint", nullable: false),
                IsSent = table.Column<bool>(type: "bit", nullable: false),
                PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HelperClick", x => x.Id);
                table.ForeignKey(
                    name: "FK_HelperClick_Player_PlayerId",
                    column: x => x.PlayerId,
                    principalTable: "Player",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Traveler",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FriendSnuid = table.Column<int>(type: "int", nullable: true),
                HelpedAt = table.Column<long>(type: "bigint", nullable: true),
                WorldObjectId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Traveler", x => x.Id);
                table.ForeignKey(
                    name: "FK_Traveler_WorldObject_WorldObjectId",
                    column: x => x.WorldObjectId,
                    principalTable: "WorldObject",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_HelperClick_PlayerId",
            table: "HelperClick",
            column: "PlayerId");

        migrationBuilder.CreateIndex(
            name: "IX_Traveler_WorldObjectId",
            table: "Traveler",
            column: "WorldObjectId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "HelperClick");

        migrationBuilder.DropTable(
            name: "Traveler");
    }
}
