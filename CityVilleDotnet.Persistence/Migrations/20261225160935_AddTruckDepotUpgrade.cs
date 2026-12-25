using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225160935_AddTruckDepotUpgrade : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "BoughtGateName",
            table: "WorldObject",
            type: "nvarchar(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE truck SET [State] = CASE WHEN EXISTS (
                SELECT 1 FROM [WorldObject] dock
                WHERE dock.[WorldId] = truck.[WorldId]
                  AND dock.[ParentMacroObjectId] = truck.[ParentMacroObjectId]
                  AND (dock.[ItemName] = 'trucking_dock_4'
                    OR (dock.[ItemName] = 'trucking_dock_3' AND (truck.[Y] < dock.[Y] OR truck.[X] < dock.[X]))
                    OR (dock.[ItemName] = 'trucking_dock_2' AND truck.[Y] < dock.[Y])
                    OR (dock.[ItemName] = 'trucking_dock' AND truck.[X] = dock.[X]))) THEN 7 ELSE 21 END
            FROM [WorldObject] truck
            WHERE truck.[ClassName] = 75 AND truck.[State] = 2
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE [WorldObject] SET [State] = 2 WHERE [State] = 21");

        migrationBuilder.DropColumn(
            name: "BoughtGateName",
            table: "WorldObject");
    }
}
