using System.Collections;
using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Franchise;
using CityVilleDotnet.Factory.FranchiseLocation;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class HarvestFranchiseTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private async Task<(Player Player, WorldObject Business)> SeedSuppliedFranchise()
    {
        var location = Faker.FranchiseLocation(commodityLeft: 15);
        var owner = Faker.Player();
        owner.Franchises.Add(Faker.Franchise(franchiseType: "test_bus_franchise", locations: [location]));

        await Context.AddAsync(owner, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var business = Faker.WorldObject(itemName: "test_bus_franchise", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.OpenBusiness(playerLevel: 1);
        business.UpdateVisits(15);
        business.SetFranchiseLocation(location, owner.Snuid.ToString());
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetGoods(50);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return (player, business);
    }

    // Same raw parameters as THarvestBusiness::perform
    private async Task<ASObject> HarvestFromClient(Player player, WorldObject business, int npcCount, int commodityLeft)
    {
        object[] parameters =
        [
            "harvest",
            new ASObject { ["id"] = business.WorldFlatId },
            1797464437,
            new object[] { new ASObject { ["npcCount"] = npcCount, ["commodityLeft"] = commodityLeft, ["freeHarvest"] = false } }
        ];

        var response = await new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build())
            .HandlePacket(parameters, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return response;
    }

    private async Task OpenFromClient(Player player, WorldObject business)
    {
        var request = new OpenBusinessRequest { Building = new BuildingOpenBusiness { Id = business.WorldFlatId } };

        await new OpenBusiness(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
    }

    private Task<WorldObject> LoadBusiness(WorldObject business)
    {
        return Context.Set<WorldObject>().AsNoTracking().Include(x => x.FranchiseLocation)
            .FirstAsync(x => x.Id == business.Id, TestContext.Current.CancellationToken);
    }

    private Task<Player> LoadPlayer(Player player)
    {
        return Context.Set<Player>().AsNoTracking().FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
    }

    private static ASObject GetFranchiseInfo(ASObject userInfo)
    {
        var world = (ASObject)userInfo["world"];
        var building = ((IEnumerable)world["objects"]).Cast<ASObject>().Single();

        return building["franchise_info"].Should().BeOfType<ASObject>().Subject;
    }

    [Fact]
    public async Task Harvest_ClientUnawareOfSupply_HarvestsBusinessAndCanReopen()
    {
        var (player, business) = await SeedSuppliedFranchise();

        await HarvestFromClient(player, business, npcCount: 15, commodityLeft: 0);

        var harvested = await LoadBusiness(business);
        var updatedPlayer = await LoadPlayer(player);
        harvested.State.Should().Be(WorldObjectState.Closed);
        harvested.FranchiseLocation!.CommodityLeft.Should().Be(15);
        updatedPlayer.Energy.Should().Be(player.Energy - 1);
        updatedPlayer.Gold.Should().Be(player.Gold + 75);

        await OpenFromClient(player, business);

        (await LoadBusiness(business)).State.Should().Be(WorldObjectState.Open);
    }

    [Fact]
    public async Task Harvest_FranchiseSaleThenBusinessHarvest_CanReopen()
    {
        var (player, business) = await SeedSuppliedFranchise();

        await HarvestFromClient(player, business, npcCount: 10, commodityLeft: 15);

        var sold = await LoadBusiness(business);
        var afterSale = await LoadPlayer(player);
        sold.State.Should().Be(WorldObjectState.ClosedHarvestable);
        sold.FranchiseLocation!.CommodityLeft.Should().Be(0);
        afterSale.Energy.Should().Be(player.Energy);
        afterSale.Gold.Should().Be(player.Gold + 60);
        afterSale.Goods.Should().Be(65);

        await HarvestFromClient(player, business, npcCount: 15, commodityLeft: 0);
        await OpenFromClient(player, business);

        (await LoadBusiness(business)).State.Should().Be(WorldObjectState.Open);
        (await LoadPlayer(player)).Gold.Should().Be(player.Gold + 60 + 75);
    }

    [Fact]
    public async Task InitUser_SuppliedFranchise_SendsFranchiseInfo()
    {
        var (player, _) = await SeedSuppliedFranchise();

        var response = await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var franchiseInfo = GetFranchiseInfo((ASObject)((ASObject)response["data"])["userInfo"]);
        franchiseInfo["commodity_left"].Should().Be(15);
        franchiseInfo["star_rating"].Should().Be(1);
    }

    [Fact]
    public async Task PreloadWorld_SuppliedFranchise_SendsFranchiseInfo()
    {
        var (player, _) = await SeedSuppliedFranchise();
        var request = new PreloadWorldRequest { VisitUserId = player.Snuid, Type = WorldType.Main };

        var response = await new PreloadWorld(Context, NullLogger<PreloadWorld>.Instance).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        GetFranchiseInfo((ASObject)response["data"])["commodity_left"].Should().Be(15);
    }

    [Fact]
    public async Task OpenWorld_SuppliedFranchise_SendsFranchiseInfo()
    {
        var (player, _) = await SeedSuppliedFranchise();
        var request = new OpenWorldRequest { OwnerId = player.Snuid, WorldType = WorldType.Main, PreloadRequired = true };

        var response = await new OpenWorld(Context, new ConfigurationBuilder().Build(), NullLogger<OpenWorld>.Instance).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        GetFranchiseInfo((ASObject)response["data"])["commodity_left"].Should().Be(15);
    }
}
