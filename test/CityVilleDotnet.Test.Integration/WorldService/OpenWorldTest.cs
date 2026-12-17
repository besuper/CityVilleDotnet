using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.WorldService;

// See test_goods_storage (50 goods) in TestData/gameSettings.xml
[Collection("Database")]
public class OpenWorldTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private async Task<ASObject> SaveAndOpenWorld(Player player, WorldType worldType)
    {
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new OpenWorldRequest { OwnerId = player.Snuid, WorldType = worldType };
        var response = await new OpenWorld(Context, new ConfigurationBuilder().Build(), NullLogger<OpenWorld>.Instance).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        return (ASObject)response["data"];
    }

    private static ASObject GetSummary(ASObject data, string worldId)
    {
        return (ASObject)((ASObject)data["world_summary"])[worldId];
    }

    [Fact]
    public async Task OpenWorld_Crews_SendsOnlyTheCrewsOfTheOpenedWorld()
    {
        var helper = Faker.Player();
        var mainBuilding = Faker.WorldObject(itemName: "test_kw_item", worldFlatId: 1);
        mainBuilding.AddCrewMember(null);
        var downtownBuilding = Faker.WorldObject(itemName: "test_kw_item", worldFlatId: 2);
        downtownBuilding.AddCrewMember(null);
        downtownBuilding.AddCrewMember(helper);
        var player = Faker.Player(world: Faker.World(objects: [mainBuilding]));
        player.AddWorld(Faker.World(type: WorldType.Downtown, objects: [downtownBuilding]));

        var data = await SaveAndOpenWorld(player, WorldType.Downtown);

        var crews = (ASObject)data["crews"];
        crews.Should().ContainSingle();
        ((List<object?>)crews["2"]).Should().BeEquivalentTo(new object[] { "-1", helper.Snuid.ToString() });
    }

    // The client replaces its whole crew map only when the value is not null
    [Fact]
    public async Task OpenWorld_NoCrew_SendsAnEmptyCrewMap()
    {
        var data = await SaveAndOpenWorld(Faker.Player(), WorldType.Main);

        ((ASObject)data["crews"]).Should().BeEmpty();
    }

    [Fact]
    public async Task OpenWorld_OtherWorldStorage_KeepsItsGoodsCapacityInTheSummary()
    {
        var player = Faker.Player(world: Faker.World(objects:
        [
            Faker.WorldObject(itemName: "test_goods_storage", className: BuildingClassType.Storage, worldFlatId: 1),
            Faker.WorldObject(itemName: "test_goods_storage", className: BuildingClassType.Storage, worldFlatId: 2),
            Faker.WorldObject(itemName: "bus_bakery", className: BuildingClassType.Business, worldFlatId: 3)
        ]));
        player.AddWorld(Faker.World(type: WorldType.Downtown));

        var data = await SaveAndOpenWorld(player, WorldType.Downtown);

        var summary = GetSummary(data, "world_main");
        var commodities = (ASObject)((ASObject)summary["commoditySummary"])["commodity"];
        ((ASObject)commodities["goods"])["capacity"].Should().Be(100);
        summary["number_of_business"].Should().Be(1);
    }

    // The client adds these counts to the quests progress, but quests are only validated on the played world
    [Fact]
    public async Task OpenWorld_ItemsByName_OnlyFilledForTheOpenedWorld()
    {
        var player = Faker.Player(world: Faker.World(objects: [Faker.WorldObject(itemName: "test_kw_item", className: BuildingClassType.Decoration)]));
        player.AddWorld(Faker.World(type: WorldType.Downtown, objects: [Faker.WorldObject(itemName: "test_kw_other", className: BuildingClassType.Decoration)]));

        var data = await SaveAndOpenWorld(player, WorldType.Downtown);

        ((ASObject)GetSummary(data, "world_main")["items_by_name"]).Should().BeEmpty();
        ((ASObject)GetSummary(data, "world_downtown")["items_by_name"])["test_kw_other"].Should().Be(1);
    }
}
