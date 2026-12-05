using AwesomeAssertions;
using CityVilleDotnet.Api.Services.FranchiseService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Franchise;
using CityVilleDotnet.Factory.FranchiseLocation;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.FranchiseService;

[Collection("Database")]
public class OnSupplyTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string NeighborUid = "10686";

    [Fact]
    public async Task OnSupply_AfterDailyBonusOfAnotherFranchiseInSameBatch_SuppliesLocation()
    {
        var location = Faker.FranchiseLocation();
        location.Uid = NeighborUid;
        location.TimeLastOperated = 1796352213;
        location.TimeLastSupplied = 1796330563;

        var player = Faker.Player();
        player.SetGoods(100);
        player.Franchises.Add(Faker.Franchise(franchiseType: "test_bus_upgradable"));
        player.Franchises.Add(Faker.Franchise(franchiseType: "test_bus_goods", locations: [location]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        // the gateway runs every call of a batch on the same DbContext
        await new OnCollectDailyBonus(Context).HandlePacket(new OnCollectDailyBonusRequest { FranchiseType = "test_bus_upgradable" }, player.Id, TestContext.Current.CancellationToken);

        var response = await new OnSupply(Context).HandlePacket(new OnSupplyRequest { FranchiseType = "test_bus_goods", NeighborUid = NeighborUid }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var supplied = await Context.Set<FranchiseLocation>().AsNoTracking().SingleAsync(x => x.Id == location.Id, TestContext.Current.CancellationToken);
        supplied.TimeLastSupplied.Should().BeGreaterThan(location.TimeLastOperated);
    }
}
