using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations
{
    [DbContext(typeof(CityVilleDbContext))]
    [Migration("20261204180000_AddShowEnergyModifierFlag")]
    public partial class AddShowEnergyModifierFlag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO [Flag] ([Name], [Value], [LastModified], [PlayerId])
                SELECT DISTINCT 'show_energy_modifier', 1, SYSDATETIMEOFFSET(), w.[PlayerId]
                FROM [World] w
                JOIN [WorldObject] o ON o.[WorldId] = w.[Id]
                WHERE o.[ClassName] = 20 AND w.[PlayerId] IS NOT NULL
                AND NOT EXISTS (SELECT 1 FROM [Flag] f WHERE f.[PlayerId] = w.[PlayerId] AND f.[Name] = 'show_energy_modifier')
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
