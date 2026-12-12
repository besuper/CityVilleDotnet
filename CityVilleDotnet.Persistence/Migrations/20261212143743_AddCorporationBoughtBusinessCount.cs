using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261212143743_AddCorporationBoughtBusinessCount : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "BoughtBusinessCount",
            table: "WorldObject",
            type: "int",
            nullable: true)
            .Annotation("SqlServer:Sparse", true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BoughtBusinessCount",
            table: "WorldObject");
    }
}
