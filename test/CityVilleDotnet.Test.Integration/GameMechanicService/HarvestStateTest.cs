using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

[Collection("Database")]
public class HarvestStateTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task HarvestState_BridgeWithPopulationItems_DistributesPopulationToResidences()
    {
        var bridge = Faker.WorldObject(itemName: "test_bridge", className: BuildingClassType.Bridge, x: 10, y: 10, worldFlatId: 5);
        var residence = Faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, x: 20, y: 20, worldFlatId: 10);
        var world = Faker.World(objects: [bridge, residence]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var startingEnergy = player.Energy;

        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());
        var request = new HarvestStateRequest { ObjectId = 5 };

        var response = await handler.HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        player.Energy.Should().Be(startingEnergy - 5);

        var updatedResidence = await Context.Set<WorldObject>()
            .Include(x => x.MechanicCounters)
            .FirstAsync(x => x.Id == residence.Id, TestContext.Current.CancellationToken);

        updatedResidence.GetBonusPopulation().Should().Be(10);
        player.GetWorld().GetCurrentPopulation().Should().Be(10);

        var inventoryItem = await Context.Set<InventoryItem>().FirstOrDefaultAsync(x => x.Name == "test_population_add", TestContext.Current.CancellationToken);
        inventoryItem.Should().BeNull();
    }

    [Fact]
    public async Task HarvestState_KeywordQuest_ProgressesHarvestMechanicByKeywords()
    {
        var bridge = Faker.WorldObject(itemName: "test_bridge", className: BuildingClassType.Bridge, x: 10, y: 10, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [bridge]));
        var quest = Faker.Quest(name: "qm_test_keywords", length: 3);
        player.Quests.Add(quest);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());

        await handler.HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        quest.Progress.Should().Equal(1, 0, 0);
    }

    [Fact]
    public async Task HarvestState_NoResidence_PopulationIsNotDistributed()
    {
        var bridge = Faker.WorldObject(itemName: "test_bridge", className: BuildingClassType.Bridge, x: 10, y: 10, worldFlatId: 5);
        var world = Faker.World(objects: [bridge]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());
        var request = new HarvestStateRequest { ObjectId = 5 };

        var response = await handler.HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        player.GetWorld().GetCurrentPopulation().Should().Be(0);

        var inventoryItem = await Context.Set<InventoryItem>().FirstOrDefaultAsync(x => x.Name == "test_population_add", TestContext.Current.CancellationToken);
        inventoryItem.Should().BeNull();
    }

    // test_supply_mall supplied with test_mall_shop_a (10 customers, 1 energy) and test_mall_shop_b (20 customers, 2 energy), both paying 5 coins per customer
    private async Task<(Player Player, WorldObject Mall)> SeedSuppliedMall(Quest? quest = null)
    {
        var mall = Faker.WorldObject(itemName: "test_supply_mall", className: BuildingClassType.Mall, x: 1, y: 1, worldFlatId: 1);
        var shopA = Faker.WorldObject(itemName: "test_mall_shop_a", className: BuildingClassType.Business, worldFlatId: 10);
        var shopB = Faker.WorldObject(itemName: "test_mall_shop_b", className: BuildingClassType.Business, worldFlatId: 11);
        shopA.StoreIn(1, 0);
        shopB.StoreIn(1, 1);
        mall.OpenStorageSupply([shopA, shopB]);
        mall.UpdateVisits(30);
        var player = Faker.Player(world: Faker.World(objects: [mall, shopA, shopB]));

        if (quest is not null)
        {
            player.Quests.Add(quest);
        }

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return (player, mall);
    }

    [Fact]
    public async Task HarvestState_SuppliedMall_PaysSuppliedShopsAndEnergyThenResetsMall()
    {
        var (player, mall) = await SeedSuppliedMall();

        var response = await new HarvestState(Context, new ConfigurationBuilder().Build()).HandlePacket(new HarvestStateRequest { ObjectId = 1 }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var storedPlayer = await Context.Set<Player>().AsNoTracking().SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Gold.Should().Be(player.Gold + 5 * 10 + 5 * 20);
        storedPlayer.Energy.Should().Be(player.Energy - (1 + 1 + 2));
        var storedMall = await Context.Set<WorldObject>().AsNoTracking().Include(x => x.SupplyResources).SingleAsync(x => x.Id == mall.Id, TestContext.Current.CancellationToken);
        storedMall.IsStorageSupplied().Should().BeFalse();
        storedMall.State.Should().Be(WorldObjectState.Static);
        storedMall.Visits.Should().Be(0);
    }

    [Fact]
    public async Task HarvestState_SuppliedMall_ProgressesHarvestQuestTasks()
    {
        var (player, _) = await SeedSuppliedMall(Faker.Quest(name: "qm_test_mall_harvest", length: 5));

        await new HarvestState(Context, new ConfigurationBuilder().Build()).HandlePacket(new HarvestStateRequest { ObjectId = 1 }, player.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();
        var quest = await Context.Set<Player>().AsNoTracking().Where(x => x.Id == player.Id).SelectMany(x => x.Quests).SingleAsync(x => x.Name == "qm_test_mall_harvest", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(1, 1, 1, 1, 1);
    }

    [Fact]
    public async Task HarvestState_Neighborhood_ReplantsStoredResidences()
    {
        var hood = Faker.WorldObject(itemName: "test_storage_hood", className: BuildingClassType.Neighborhood, worldFlatId: 5);
        var house = Faker.WorldObject(itemName: "test_family_house", state: WorldObjectState.Grown, plantTime: 1000, worldFlatId: 10);
        var world = Faker.World(objects: [hood, house]);
        world.StoreObject(hood, GameSettingsManager.Instance.GetItem("test_storage_hood")!, house);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var updatedHouse = await Context.Set<WorldObject>().AsNoTracking().FirstAsync(x => x.Id == house.Id, TestContext.Current.CancellationToken);
        updatedHouse.State.Should().Be(WorldObjectState.Planted);
        updatedHouse.PlantTime.Should().BeGreaterThan(1000);
    }

    [Fact]
    public async Task HarvestState_Neighborhood_PaysResidencesAndTakesTheirEnergy()
    {
        var hood = Faker.WorldObject(itemName: "test_harvest_hood", className: BuildingClassType.Neighborhood, worldFlatId: 5);
        var first = Faker.WorldObject(itemName: "test_harvest_house", worldFlatId: 10);
        var second = Faker.WorldObject(itemName: "test_harvest_house", worldFlatId: 11);
        var world = Faker.World(objects: [hood, first, second]);
        world.StoreObject(hood, GameSettingsManager.Instance.GetItem("test_harvest_hood")!, first);
        world.StoreObject(hood, GameSettingsManager.Instance.GetItem("test_harvest_hood")!, second);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var goldBefore = player.Gold;
        var energyBefore = player.Energy;
        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        player.Energy.Should().Be(energyBefore - (1 + 2 + 2 - 1));
        player.Gold.Should().Be(goldBefore + 2 * 150);
    }

    [Fact]
    public async Task HarvestState_SuperNeighborhood_ReplantsResidencesOfItsNeighborhoods()
    {
        var superHood = Faker.WorldObject(itemName: "test_storage_superhood", className: BuildingClassType.SuperNeighborhood, worldFlatId: 5);
        var hood = Faker.WorldObject(itemName: "test_storage_hood", className: BuildingClassType.Neighborhood, worldFlatId: 6);
        var house = Faker.WorldObject(itemName: "test_family_house", state: WorldObjectState.Grown, plantTime: 1000, worldFlatId: 10);
        var world = Faker.World(objects: [superHood, hood, house]);
        world.StoreObject(hood, GameSettingsManager.Instance.GetItem("test_storage_hood")!, house);
        world.StoreObject(superHood, GameSettingsManager.Instance.GetItem("test_storage_superhood")!, hood);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var objects = await Context.Set<WorldObject>().AsNoTracking().Where(x => x.Id == house.Id || x.Id == hood.Id).ToListAsync(TestContext.Current.CancellationToken);
        objects.Single(x => x.Id == house.Id).State.Should().Be(WorldObjectState.Planted);
        objects.Single(x => x.Id == hood.Id).State.Should().Be(WorldObjectState.Static);
    }

    [Fact]
    public async Task HarvestState_Neighborhood_ProgressesHarvestQuestTasksWithStoredResidences()
    {
        var hood = Faker.WorldObject(itemName: "test_harvest_hood", className: BuildingClassType.Neighborhood, worldFlatId: 5);
        var first = Faker.WorldObject(itemName: "test_family_house", className: BuildingClassType.Residence, worldFlatId: 10);
        var second = Faker.WorldObject(itemName: "test_family_house", className: BuildingClassType.Residence, worldFlatId: 11);
        var world = Faker.World(objects: [hood, first, second]);
        world.StoreObject(hood, GameSettingsManager.Instance.GetItem("test_harvest_hood")!, first);
        world.StoreObject(hood, GameSettingsManager.Instance.GetItem("test_harvest_hood")!, second);
        var player = Faker.Player(world: world);
        var quest = Faker.Quest(name: "qm_test_stored_harvest", length: 5);
        player.Quests.Add(quest);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());

        await handler.HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        quest.Progress.Should().Equal(2, 2, 2, 2, 1);
    }

    [Fact]
    public async Task HarvestState_SuperNeighborhood_ProgressesHarvestQuestTasksWithResidencesOfItsNeighborhoods()
    {
        var superHood = Faker.WorldObject(itemName: "test_storage_superhood", className: BuildingClassType.SuperNeighborhood, worldFlatId: 5);
        var hood = Faker.WorldObject(itemName: "test_storage_hood", className: BuildingClassType.Neighborhood, worldFlatId: 6);
        var house = Faker.WorldObject(itemName: "test_family_house", className: BuildingClassType.Residence, worldFlatId: 10);
        var world = Faker.World(objects: [superHood, hood, house]);
        world.StoreObject(hood, GameSettingsManager.Instance.GetItem("test_storage_hood")!, house);
        world.StoreObject(superHood, GameSettingsManager.Instance.GetItem("test_storage_superhood")!, hood);
        var player = Faker.Player(world: world);
        var quest = Faker.Quest(name: "qm_test_stored_harvest", length: 5);
        player.Quests.Add(quest);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new HarvestState(Context, new ConfigurationBuilder().Build());

        await handler.HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        quest.Progress.Should().Equal(1, 1, 1, 1, 0);
    }

    // test_loot_permits_center: 2 permits at most, then 10 coins
    [Fact]
    public async Task HarvestState_PermitCenter_StopsGivingPermitsAtCap()
    {
        var center = Faker.WorldObject(itemName: "test_loot_permits_center", className: BuildingClassType.Municipal, x: 10, y: 10, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [center]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        for (var i = 0; i < 3; i++)
        {
            Context.ChangeTracker.Clear();

            var response = await new HarvestState(Context, new ConfigurationBuilder().Build()).HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

            response["errorType"].Should().Be(0);
        }

        Context.ChangeTracker.Clear();
        var storedPlayer = await Context.Set<Player>().AsNoTracking().AsSplitQuery().Include(x => x.InventoryItems).Include(x => x.Flags).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);

        storedPlayer.CountInventoryItem("permits").Should().Be(2);
        storedPlayer.GetPermitCenterCount().Should().Be(2);
        storedPlayer.Gold.Should().Be(player.Gold + 10);
        storedPlayer.RollCounter.Should().Be(3);
    }

    // 5.075 coins per customer, customerCapacity 100 (stations only have commodityReq 80), rounded up like the client
    [Theory]
    [InlineData("test_social_business", BuildingClassType.SocialBusiness, 508)]
    [InlineData("test_harvest_hotel", BuildingClassType.Hotel, 508)]
    [InlineData("test_harvest_station", BuildingClassType.MonorailStation, 406)]
    [InlineData("test_harvest_station", BuildingClassType.GondolaStation, 406)]
    public async Task HarvestState_CustomerBuilding_PaysCoinsForEveryRequiredCustomer(string itemName, BuildingClassType className, int coins)
    {
        var building = Faker.WorldObject(itemName: itemName, className: className, state: WorldObjectState.ClosedHarvestable, worldFlatId: 5);
        building.UpdateVisits(100);
        var player = Faker.Player(world: Faker.World(objects: [building]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new HarvestState(Context, new ConfigurationBuilder().Build()).HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var storedPlayer = await Context.Set<Player>().AsNoTracking().SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Gold.Should().Be(player.Gold + coins);
    }

    // social business guests on floors 1 and 2 give 10% + 15%, hotel guests give nothing
    [Theory]
    [InlineData("test_social_business", BuildingClassType.SocialBusiness, 635)]
    [InlineData("test_harvest_hotel", BuildingClassType.Hotel, 508)]
    public async Task HarvestState_BuildingWithGuests_PaysGuestsBonusThenChecksThemOut(string itemName, BuildingClassType className, int coins)
    {
        var building = Faker.WorldObject(itemName: itemName, className: className, state: WorldObjectState.ClosedHarvestable, worldFlatId: 5);
        building.UpdateVisits(100);
        building.AddCustomerSource("friend", 30);
        var player = Faker.Player(world: Faker.World(objects: [building]));
        var otherBuildingGuest = Faker.HotelGuest(hotelId: 6);
        player.HotelGuests.AddRange([Faker.HotelGuest(hotelId: 5, floor: 1), Faker.HotelGuest(hotelId: 5, floor: 2), otherBuildingGuest]);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new HarvestState(Context, new ConfigurationBuilder().Build()).HandlePacket(new HarvestStateRequest { ObjectId = 5 }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
        var storedPlayer = await Context.Set<Player>().AsNoTracking().Include(x => x.HotelGuests).SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Gold.Should().Be(player.Gold + coins);
        storedPlayer.HotelGuests.Should().ContainSingle().Which.Id.Should().Be(otherBuildingGuest.Id);
        var storedBuilding = await Context.Set<WorldObject>().AsNoTracking().Include(x => x.CustomerSources).SingleAsync(x => x.Id == building.Id, TestContext.Current.CancellationToken);
        storedBuilding.State.Should().Be(WorldObjectState.Closed);
        storedBuilding.Visits.Should().Be(0);
        storedBuilding.CustomerSources.Should().BeEmpty();
    }
}
