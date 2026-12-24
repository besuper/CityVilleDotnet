using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityVilleDotnet.Persistence.Migrations
{
    [DbContext(typeof(CityVilleDbContext))]
    [Migration("20261224120000_SwapAlpsTrackerQuests")]
    public partial class SwapAlpsTrackerQuests : Migration
    {
        private const string SwapSql = "UPDATE [Quest] SET [Name] = CASE [Name] WHEN 'qh_alps_tracker_2' THEN 'qh_alps_tracker_3' ELSE 'qh_alps_tracker_2' END WHERE [Name] IN ('qh_alps_tracker_2', 'qh_alps_tracker_3')";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SwapSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SwapSql);
        }
    }
}
