using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations
{
    [DbContext(typeof(CityVilleDbContext))]
    [Migration("20261225191500_FixStoredPlotNames")]
    public partial class FixStoredPlotNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Buildings with a contract were stored under their contract name, so they could never be placed again
            migrationBuilder.Sql("UPDATE i SET i.[Name] = o.[ItemName] FROM [InventoryItem] i INNER JOIN [WorldObject] o ON o.[Id] = i.[StoredObjectId] WHERE i.[StorageType] IS NOT NULL AND i.[Name] = o.[ContractName] AND i.[Name] <> o.[ItemName]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
