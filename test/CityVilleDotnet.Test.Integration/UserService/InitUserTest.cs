using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.GlobalTableOverride;
using CityVilleDotnet.Factory.HelperClick;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Traveler;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CityVilleDotnet.Test.Integration.UserService;

// See <grantItems> and test_grant_pad (upgrades to test_grant_pad_2) in TestData/gameSettings.xml
[Collection("Database")]
public class InitUserTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task InitUser_EligibleGrant_AddsItemToInventory()
    {
        var player = Faker.Player();
        player.SetLevel(10);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new InitUser(Context, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        player.CountInventoryItem("test_grant_pad").Should().Be(1);
        player.Flags.Should().Contain(x => x.Name == "grant_test_grant_level");
    }

    [Fact]
    public async Task InitUser_UpgradeOwnedInOtherWorld_SkipsGrant()
    {
        var player = Faker.Player();
        player.SetLevel(10);
        player.AddWorld(Faker.World(type: WorldType.Downtown, objects: [Faker.WorldObject(itemName: "test_grant_pad_2", className: BuildingClassType.Decoration)]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new InitUser(Context, new ConfigurationBuilder().Build());

        await handler.HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        player.CountInventoryItem("test_grant_pad").Should().Be(0);
        player.Flags.Should().Contain(x => x.Name == "grant_test_grant_level");
    }

    [Fact]
    public async Task InitUser_SameTableFromBuildingAndQuest_SendsBothSources()
    {
        var provider = Faker.WorldObject(itemName: "test_global_table_provider", className: BuildingClassType.Decoration);
        var player = Faker.Player(world: Faker.World(objects: [provider]));
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "qm_test_global_table"));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var featureData = (ASObject)((ASObject)response["data"])["featureData"];
        var business = (ASObject)((ASObject)featureData["globalTable"])["Business"];
        business["test_global_a_table"].Should().Be("qm_test_global_table,none");
    }

    [Fact]
    public async Task InitUser_CountedItems_SendsItemCountsOfEveryWorld()
    {
        var storedStatue = Faker.WorldObject(itemName: "test_counted_statue", className: BuildingClassType.Decoration, worldFlatId: 2);
        storedStatue.StoreIn(1, 0);
        var player = Faker.Player(world: Faker.World(objects:
        [
            Faker.WorldObject(itemName: "test_counted_statue", className: BuildingClassType.Decoration, worldFlatId: 1),
            storedStatue,
            Faker.WorldObject(itemName: "test_kw_item", className: BuildingClassType.Decoration, worldFlatId: 3)
        ]));
        player.AddWorld(Faker.World(type: WorldType.Downtown, objects:
        [
            Faker.WorldObject(itemName: "test_counted_statue", className: BuildingClassType.Decoration, worldFlatId: 1),
            Faker.WorldObject(itemName: "test_scaled_garden", className: BuildingClassType.Garden, worldFlatId: 2)
        ]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var featureData = (ASObject)((ASObject)response["data"])["featureData"];
        var itemCounts = (ASObject)featureData["itemCounts"];
        itemCounts.Should().HaveCount(2);
        itemCounts["test_counted_statue"].Should().Be(2);
        itemCounts["test_scaled_garden"].Should().Be(1);
    }

    [Fact]
    public async Task InitUser_HelperClicksAndTravelers_AreSentForEveryWorld()
    {
        var plane = Faker.WorldObject(itemName: "test_vacation_plane", className: BuildingClassType.Airplane, contractName: "test_destination", state: WorldObjectState.Planted, worldFlatId: 5);
        plane.AddTraveler(Faker.FriendTraveler(friendSnuid: 22));
        var player = Faker.Player();
        player.AddWorld(Faker.World(type: WorldType.Downtown, objects: [plane]));
        player.HelperClicks.Add(Faker.HelperClick(friendSnuid: 33));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var data = (ASObject)response["data"];
        var helperClicks = (ASObject)((ASObject)data["featureData"])["helperClicks"];
        ((ASObject)helperClicks["vacationDestination"]).Should().ContainKey("i33");
        var playerData = (ASObject)((ASObject)data["userInfo"])["player"];
        ((ASObject)playerData["friendRewards"]).Should().ContainKey("test_destination_traveler");

        Context.ChangeTracker.Clear();

        var storedPlayer = await Context.Set<Player>().Include(x => x.HelperClicks).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.HelperClicks.Should().ContainSingle().Which.IsSent.Should().BeTrue();
    }

    // WonderCraftingData crashes the client when unlockedWonders is missing
    [Theory]
    [InlineData("wonderCraftingS01")]
    [InlineData("naturalWondersS01")]
    public async Task InitUser_WonderCrafting_SendsUnlockedWonders(string featureName)
    {
        var player = Faker.Player();

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var response = await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var featureData = (ASObject)((ASObject)response["data"])["featureData"];
        ((ASObject)featureData[featureName])["unlockedWonders"].Should().NotBeNull();
    }

    // test_tower_3 is the last level: it only has a pack while the player holds its coupon
    [Fact]
    public async Task InitUser_MechanicPacks_AreRefreshedInEveryWorld()
    {
        var tower = Faker.WorldObject(itemName: "test_tower_1", className: BuildingClassType.Skyscraper);
        var formerWonder = Faker.WorldObject(itemName: "test_tower_3", className: BuildingClassType.Skyscraper, worldFlatId: 5);
        formerWonder.SetMechanicPack("test_tower_wonder");
        var downtownWonder = Faker.WorldObject(itemName: "test_tower_3", className: BuildingClassType.Skyscraper, worldFlatId: 7);
        var player = Faker.Player(world: Faker.World(objects: [tower, formerWonder]));
        player.AddWorld(Faker.World(type: WorldType.Downtown, objects: [downtownWonder]));
        player.GiveCoupon("test_tower_coupon", 7);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var packs = await Context.Set<WorldObject>().AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.MechanicPackName, TestContext.Current.CancellationToken);
        packs[tower.Id].Should().Be("test_tower_upgrade");
        packs[formerWonder.Id].Should().BeNull();
        packs[downtownWonder.Id].Should().Be("test_tower_wonder");
    }
}
