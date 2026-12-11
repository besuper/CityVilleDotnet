using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261210201122_AddHotelGuests : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "VisitedWorldType",
            table: "Player",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "HotelGuest",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                World = table.Column<int>(type: "int", nullable: false),
                HotelId = table.Column<int>(type: "int", nullable: false),
                GuestSnuid = table.Column<int>(type: "int", nullable: false),
                Floor = table.Column<int>(type: "int", nullable: false),
                Timestamp = table.Column<long>(type: "bigint", nullable: false),
                VipStatus = table.Column<int>(type: "int", nullable: false),
                GotGift = table.Column<int>(type: "int", nullable: false),
                UgcId = table.Column<int>(type: "int", nullable: false),
                Message = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                Reported = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PlayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HotelGuest", x => x.Id);
                table.ForeignKey(
                    name: "FK_HotelGuest_Player_PlayerId",
                    column: x => x.PlayerId,
                    principalTable: "Player",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WorldObjectCustomerSource",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Source = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Count = table.Column<int>(type: "int", nullable: false),
                WorldObjectId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorldObjectCustomerSource", x => x.Id);
                table.ForeignKey(
                    name: "FK_WorldObjectCustomerSource_WorldObject_WorldObjectId",
                    column: x => x.WorldObjectId,
                    principalTable: "WorldObject",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_HotelGuest_PlayerId",
            table: "HotelGuest",
            column: "PlayerId");

        migrationBuilder.CreateIndex(
            name: "IX_WorldObjectCustomerSource_WorldObjectId",
            table: "WorldObjectCustomerSource",
            column: "WorldObjectId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "HotelGuest");

        migrationBuilder.DropTable(
            name: "WorldObjectCustomerSource");

        migrationBuilder.DropColumn(
            name: "VisitedWorldType",
            table: "Player");
    }
}
