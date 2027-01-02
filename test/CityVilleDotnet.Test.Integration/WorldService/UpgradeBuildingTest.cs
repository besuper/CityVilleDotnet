using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.GlobalTableOverride;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

// test_bus_upgradable requires level 2 and 5 upgrade actions, then becomes test_bus_upgradable_2 (commodityReq 20) and gives 100 coins
// onUpgrade: resetUpgradeActionCount, visits = maxVisits, closeBusiness + makeHarvestable
[Collection("Database")]
public class UpgradeBuildingTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private static UpgradeBuildingRequest CreateUpgradeBuildingRequest(int id)
    {
        return new UpgradeBuildingRequest
        {
            Building = new BuildingUpgradeBuildingRequest
            {
                Id = id
            }
        };
    }

    [Fact]
    public async Task UpgradeBuilding_RequirementsMet_UpgradesBusinessReadyToHarvest()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.SetUpgradeAction(5);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);
        player.SetLevel(2);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var goldBefore = player.Gold;
        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedBusiness = await Context.Set<WorldObject>().FirstAsync(x => x.Id == business.Id, TestContext.Current.CancellationToken);

        updatedBusiness.ItemName.Should().Be("test_bus_upgradable_2");
        updatedBusiness.State.Should().Be(WorldObjectState.ClosedHarvestable);
        updatedBusiness.Visits.Should().Be(20);
        updatedBusiness.UpgradeActionCount.Should().Be(0);
        updatedBusiness.CanHarvest().Should().BeTrue();
        player.Gold.Should().Be(goldBefore + 100);
    }

    [Fact]
    public async Task UpgradeBuilding_RandomUpgradeNotRolled_RollsAndGrantsToken()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_crate", className: BuildingClassType.Decoration, x: 10, y: 10);
        var headquarters = Faker.WorldObject(itemName: "mun_national_park_hq_2", className: BuildingClassType.Municipal, x: 20, y: 20);
        var player = Faker.Player(world: Faker.World(objects: [crate, headquarters]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(crate.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedCrate = storedPlayer.GetWorld().GetBuildingById(crate.WorldFlatId)!;

        storedCrate.ItemName.Should().Be("test_mystery_c");
        storedCrate.UpgradeItemName.Should().BeNull();
        storedPlayer.FeatureRollCounters.Should().ContainSingle(x => x.Feature == "lootTables" && x.Count == 1);
        storedPlayer.CountInventoryItem("test_mystery_c_token").Should().Be(1);
    }

    [Fact]
    public async Task UpgradeBuilding_RandomUpgradeAlreadyRolled_UsesStoredItemWithoutRolling()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_crate", className: BuildingClassType.Decoration, x: 10, y: 10);
        crate.SetUpgradeItemName("test_mystery_b");
        var player = Faker.Player(world: Faker.World(objects: [crate]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(crate.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedCrate = storedPlayer.GetWorld().GetBuildingById(crate.WorldFlatId)!;

        storedCrate.ItemName.Should().Be("test_mystery_b");
        storedCrate.UpgradeItemName.Should().BeNull();
        storedPlayer.FeatureRollCounters.Should().BeEmpty();
        storedPlayer.CountInventoryItem("test_mystery_b_token").Should().Be(1);
    }

    [Fact]
    public async Task UpgradeBuilding_MysteryCollectionFixedUpgrade_GrantsTokenWithoutRolling()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_fixed", className: BuildingClassType.Decoration, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [crate]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(crate.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(crate.WorldFlatId)!.ItemName.Should().Be("test_mystery_a");
        storedPlayer.FeatureRollCounters.Should().BeEmpty();
        storedPlayer.CountInventoryItem("test_mystery_a_token").Should().Be(1);
    }

    [Fact]
    public async Task UpgradeBuilding_MysteryCollectionLastToken_TradesCollectionIn()
    {
        var crate = Faker.WorldObject(itemName: "test_mystery_fixed", className: BuildingClassType.Decoration, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [crate]));
        player.AddItem("test_mystery_c_token");

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var goldBefore = player.Gold;
        Context.ChangeTracker.Clear();

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(crate.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.HasItem("test_mystery_a_token").Should().BeFalse();
        storedPlayer.HasItem("test_mystery_c_token").Should().BeFalse();
        storedPlayer.CountInventoryItem("test_mystery_reward").Should().Be(1);
        storedPlayer.Gold.Should().Be(goldBefore + 500);
        storedPlayer.Collections.Should().ContainSingle(x => x.Name == "test_mystery_collection" && x.TradeIns == 1);

        var orphanTokens = await Context.Set<InventoryItem>().AsNoTracking()
            .CountAsync(x => x.Name == "test_mystery_a_token" || x.Name == "test_mystery_c_token", TestContext.Current.CancellationToken);
        orphanTokens.Should().Be(0);
    }

    private async Task<Player> LoadPlayerAsync(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Collections)
            .Include(x => x.InventoryItems)
            .FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task UpgradeBuilding_NotEnoughUpgradeActions_ReturnsForceReload()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.SetUpgradeAction(4);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);
        player.SetLevel(2);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.ForceReload);
        business.ItemName.Should().Be("test_bus_upgradable");
        business.UpgradeActionCount.Should().Be(4);
    }

    [Fact]
    public async Task UpgradeBuilding_LevelTooLow_ReturnsForceReload()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10);
        business.SetUpgradeAction(5);
        var world = Faker.World(objects: [business]);
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.ForceReload);
        business.ItemName.Should().Be("test_bus_upgradable");
    }

    [Fact]
    public async Task UpgradeBuilding_Upgraded_RemovesOnlyTablesOfTheBuilding()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10, worldFlatId: 7);
        business.SetUpgradeAction(5);
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetLevel(2);
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Community", table: "test_global_z_table", source: "7"));
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "8"));
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "qm_test_global_table"));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var overrides = await GetOverrides(player.Id);

        overrides.Select(x => x.Source).Should().BeEquivalentTo(new[] { "8", "qm_test_global_table" });
    }

    [Fact]
    public async Task UpgradeBuilding_Rejected_KeepsTablesOfTheBuilding()
    {
        var business = Faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: 10, y: 10, worldFlatId: 7);
        business.SetUpgradeAction(4);
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetLevel(2);
        player.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpgradeBuilding(Context);

        var response = await handler.HandlePacket(CreateUpgradeBuildingRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.ForceReload);
        (await GetOverrides(player.Id)).Should().ContainSingle(x => x.Source == "7");
    }

    private async Task<List<GlobalTableOverride>> GetOverrides(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>()
            .Where(x => x.Id == playerId)
            .SelectMany(x => x.GlobalTableOverrides)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    // test_crew_mun_upgradable: gate "pre_upgrade" needs 3 crew members, upgrades to test_mun_cash_upgradable_2
    [Fact]
    public async Task UpgradeBuilding_CrewGateFilledWithCrewBonus_RemovesBonusItemAndAddsCrew()
    {
        var municipal = Faker.WorldObject(itemName: "test_crew_mun_upgradable", className: BuildingClassType.Municipal, x: 10, y: 10);
        municipal.AddCrewMember(null);
        var player = Faker.Player(world: Faker.World(objects: [municipal]));
        player.AddItem("crew_bonus", 2);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(municipal.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var crewMembers = await Context.Set<WorldObject>().AsNoTracking().Where(x => x.Id == municipal.Id).SelectMany(x => x.CrewMembers).ToListAsync(TestContext.Current.CancellationToken);

        storedPlayer.GetWorld().GetBuildingById(municipal.WorldFlatId)!.ItemName.Should().Be("test_mun_cash_upgradable_2");
        storedPlayer.HasItem("crew_bonus").Should().BeFalse();
        crewMembers.Should().HaveCount(3);
    }

    [Fact]
    public async Task UpgradeBuilding_NotEnoughCrewBonus_KeepsBonusAndCrew()
    {
        var municipal = Faker.WorldObject(itemName: "test_crew_mun_upgradable", className: BuildingClassType.Municipal, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [municipal]));
        player.AddItem("crew_bonus", 2);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(municipal.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var crewMembers = await Context.Set<WorldObject>().AsNoTracking().Where(x => x.Id == municipal.Id).SelectMany(x => x.CrewMembers).ToListAsync(TestContext.Current.CancellationToken);

        storedPlayer.CountInventoryItem("crew_bonus").Should().Be(2);
        crewMembers.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public async Task UpgradeBuilding_CrewGateComplete_UpgradesWithoutCash(int cash)
    {
        var municipal = Faker.WorldObject(itemName: "test_crew_mun_upgradable", className: BuildingClassType.Municipal, x: 10, y: 10);
        municipal.AddCrewMember(null);
        municipal.AddCrewMember(null);
        municipal.AddCrewMember(null);
        var player = Faker.Player(world: Faker.World(objects: [municipal]));
        player.SetCash(cash);
        player.AddItem("crew_bonus", 2);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(municipal.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(municipal.WorldFlatId)!.ItemName.Should().Be("test_mun_cash_upgradable_2");
        storedPlayer.CountInventoryItem("crew_bonus").Should().Be(2);
        storedPlayer.Cash.Should().Be(cash);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public async Task UpgradeBuilding_NoUpgradeGate_UpgradesWithoutCash(int cash)
    {
        var municipal = Faker.WorldObject(itemName: "test_mun_cash_upgradable", className: BuildingClassType.Municipal, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [municipal]));
        player.SetCash(cash);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(municipal.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(municipal.WorldFlatId)!.ItemName.Should().Be("test_mun_cash_upgradable_2");
        storedPlayer.Cash.Should().Be(cash);
    }

    private async Task<Player> SeedPackBuilding(WorldObject building, int level, params (string Name, int Amount)[] materials)
    {
        var player = Faker.Player(world: Faker.World(objects: [building]));
        player.SetLevel(level);
        player.SetCash(1000);

        foreach (var (name, amount) in materials)
        {
            player.AddItem(name, amount);
        }

        player.RefreshMechanicPack(building);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    // The upgrade gate of test_tower_1 is only declared by its test_tower_upgrade pack
    [Fact]
    public async Task UpgradeBuilding_SkyscraperWithMaterials_ConsumesMaterialsInsteadOfCash()
    {
        var tower = Faker.WorldObject(itemName: "test_tower_1", className: BuildingClassType.Skyscraper, x: 10, y: 10);
        var player = await SeedPackBuilding(tower, 1, ("test_tower_tube", 2), ("test_tower_bolts", 5));

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(tower.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedTower = storedPlayer.GetWorld().GetBuildingById(tower.WorldFlatId)!;

        storedTower.ItemName.Should().Be("test_tower_2");
        storedTower.MechanicPackName.Should().Be("test_tower_upgrade");
        storedPlayer.CountInventoryItem("test_tower_tube").Should().Be(0);
        storedPlayer.CountInventoryItem("test_tower_bolts").Should().Be(3);
        storedPlayer.Cash.Should().Be(1000);
    }

    [Fact]
    public async Task UpgradeBuilding_SkyscraperMissingMaterial_ChangesNothing()
    {
        var tower = Faker.WorldObject(itemName: "test_tower_1", className: BuildingClassType.Skyscraper, x: 10, y: 10);
        var player = await SeedPackBuilding(tower, 1, ("test_tower_tube", 2), ("test_tower_bolts", 1));

        var act = () => new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(tower.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>().WithMessage("Not enough item test_tower_bolts*");

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(tower.WorldFlatId)!.ItemName.Should().Be("test_tower_1");
        storedPlayer.CountInventoryItem("test_tower_tube").Should().Be(2);
        storedPlayer.CountInventoryItem("test_tower_bolts").Should().Be(1);
        storedPlayer.Cash.Should().Be(1000);
    }

    [Fact]
    public async Task UpgradeBuilding_SkyscraperReachesLastLevel_LeavesUpgradePack()
    {
        var tower = Faker.WorldObject(itemName: "test_tower_2", className: BuildingClassType.Skyscraper, x: 10, y: 10);
        var player = await SeedPackBuilding(tower, 1, ("test_tower_tube", 3), ("test_tower_bolts", 3));

        await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(tower.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        var storedTower = (await LoadPlayerAsync(player.Id)).GetWorld().GetBuildingById(tower.WorldFlatId)!;

        storedTower.ItemName.Should().Be("test_tower_3");
        storedTower.MechanicPackName.Should().BeNull();
    }

    [Fact]
    public async Task UpgradeBuilding_GovernmentCenter_ConsumesMaterialsInsteadOfCash()
    {
        var govCenter = Faker.WorldObject(itemName: "test_govcenter_1", className: BuildingClassType.MunicipalCenter, x: 10, y: 10);
        var player = await SeedPackBuilding(govCenter, 1, ("test_govcenter_clock", 4));

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(govCenter.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedGovCenter = storedPlayer.GetWorld().GetBuildingById(govCenter.WorldFlatId)!;

        storedGovCenter.ItemName.Should().Be("test_govcenter_2");
        storedGovCenter.MechanicPackName.Should().Be("test_govcenter_neighborhood");
        storedPlayer.CountInventoryItem("test_govcenter_clock").Should().Be(0);
        storedPlayer.Cash.Should().Be(1000);
    }

    // Below level 15 the barn has no pack and uses the upgrade gate of its own mechanics
    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    public async Task UpgradeBuilding_BarnWithCompositeGate_ConsumesMaterialsWithOrWithoutPack(int level)
    {
        var barn = Faker.WorldObject(itemName: "test_barn_1", className: BuildingClassType.Storage, x: 10, y: 10);
        var player = await SeedPackBuilding(barn, level, ("test_barn_siding", 5), ("test_barn_nails", 6));

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(barn.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(barn.WorldFlatId)!.ItemName.Should().Be("test_barn_2");
        storedPlayer.CountInventoryItem("test_barn_siding").Should().Be(0);
        storedPlayer.CountInventoryItem("test_barn_nails").Should().Be(1);
        storedPlayer.Cash.Should().Be(1000);
    }

    [Fact]
    public async Task UpgradeBuilding_OpenGala_StaysOpenWithoutCost()
    {
        var gala = Faker.WorldObject(itemName: "test_gala_1", className: BuildingClassType.Party, state: WorldObjectState.Open, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [gala]));
        player.SetCash(1000);
        player.Quests.Add(Faker.Quest(name: "q_test_gala_3", length: 1, questType: QuestType.Completed));
        player.RefreshMechanicPack(gala);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(gala.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedGala = storedPlayer.GetWorld().GetBuildingById(gala.WorldFlatId)!;

        storedGala.ItemName.Should().Be("test_gala_2");
        storedGala.State.Should().Be(WorldObjectState.Open);
        storedGala.MechanicPackName.Should().Be("test_gala_biz");
        storedPlayer.Cash.Should().Be(1000);
    }

    // Same sequence as CustomResidenceUpgradeDialog::finishButtonHandler: the floor is added, then the building is upgraded
    [Theory]
    [InlineData("test_customres_good_floor1", 2)]
    [InlineData("test_customres_best_floor1", 5)]
    public async Task UpgradeBuilding_CustomResidence_ConsumesMaterialsOfTheChosenFloor(string floorName, int amount)
    {
        var residence = Faker.WorldObject(itemName: "test_customres_1", className: BuildingClassType.CustomResidence, x: 10, y: 10);
        var player = await SeedPackBuilding(residence, 1, ("test_customres_paint", 6), ("test_customres_windows", 6));

        var slotsRequest = new SlotsRequest
        {
            ObjectId = residence.WorldFlatId,
            Action = new SlotsActionRequest { Operation = "fillSlot", Args = [0, floorName] }
        };

        await new Slots(Context).HandlePacket(slotsRequest, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(residence.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var storedSlots = await LoadSlotsAsync(residence.Id);

        storedPlayer.GetWorld().GetBuildingById(residence.WorldFlatId)!.ItemName.Should().Be("test_customres_2");
        storedSlots.Should().ContainSingle(x => x.SlotIndex == 0 && x.ItemName == floorName);
        storedPlayer.CountInventoryItem("test_customres_paint").Should().Be(6 - amount);
        storedPlayer.CountInventoryItem("test_customres_windows").Should().Be(6 - amount);
        storedPlayer.Cash.Should().Be(1000);
    }

    // The gate of test_customres_2 asks for paint and windows, its second floor only for blinds
    [Fact]
    public async Task UpgradeBuilding_CustomResidenceSecondFloor_IgnoresBuildingAndFirstFloorMaterials()
    {
        var residence = Faker.WorldObject(itemName: "test_customres_2", className: BuildingClassType.CustomResidence, x: 10, y: 10);
        residence.FillSlot(0, "test_customres_best_floor1", 5);
        residence.FillSlot(1, "test_customres_good_floor2", 5);
        var player = await SeedPackBuilding(residence, 1, ("test_customres_paint", 1), ("test_customres_blinds", 3));

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(residence.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(residence.WorldFlatId)!.ItemName.Should().Be("test_customres_3");
        storedPlayer.CountInventoryItem("test_customres_blinds").Should().Be(0);
        storedPlayer.CountInventoryItem("test_customres_paint").Should().Be(1);
        storedPlayer.Cash.Should().Be(1000);
    }

    [Fact]
    public async Task UpgradeBuilding_CustomResidenceMissingFloorMaterial_ChangesNothing()
    {
        var residence = Faker.WorldObject(itemName: "test_customres_1", className: BuildingClassType.CustomResidence, x: 10, y: 10);
        residence.FillSlot(0, "test_customres_best_floor1", 5);
        var player = await SeedPackBuilding(residence, 1, ("test_customres_paint", 5), ("test_customres_windows", 2));

        var act = () => new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(residence.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>().WithMessage("Not enough item test_customres_windows*");

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(residence.WorldFlatId)!.ItemName.Should().Be("test_customres_1");
        storedPlayer.CountInventoryItem("test_customres_paint").Should().Be(5);
        storedPlayer.CountInventoryItem("test_customres_windows").Should().Be(2);
        storedPlayer.Cash.Should().Be(1000);
    }

    private async Task<List<WorldObjectSlot>> LoadSlotsAsync(int worldObjectId)
    {
        return await Context.Set<WorldObject>()
            .AsNoTracking()
            .Where(x => x.Id == worldObjectId)
            .SelectMany(x => x.Slots)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    // test_loot_skyscraper_3 only defines a default table, upgradeLoot (7 coins) comes from test_loot_skyscraper_1
    [Fact]
    public async Task UpgradeBuilding_InheritedUpgradeLoot_RollsOnce()
    {
        var skyscraper = Faker.WorldObject(itemName: "test_loot_skyscraper_1", className: BuildingClassType.Skyscraper, x: 10, y: 10);
        var player = Faker.Player(world: Faker.World(objects: [skyscraper]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(skyscraper.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);

        storedPlayer.GetWorld().GetBuildingById(skyscraper.WorldFlatId)!.ItemName.Should().Be("test_loot_skyscraper_3");
        storedPlayer.Gold.Should().Be(player.Gold + 7);
        storedPlayer.RollCounter.Should().Be(1);
    }

    [Fact]
    public async Task UpgradeBuilding_SkyscraperToLastLevel_GivesItsCoupon()
    {
        var tower = Faker.WorldObject(itemName: "test_sky_5", className: BuildingClassType.Skyscraper, x: 10, y: 10);
        var player = await SeedPackBuilding(tower, 1);

        var response = await new UpgradeBuilding(Context).HandlePacket(CreateUpgradeBuildingRequest(tower.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayerAsync(player.Id);
        var coupon = await Context.Set<Coupon>().AsNoTracking().SingleAsync(x => x.Name == "test_sky_coupon", TestContext.Current.CancellationToken);

        coupon.WorldFlatId.Should().Be(tower.WorldFlatId);
        storedPlayer.GetWorld().GetBuildingById(tower.WorldFlatId)!.MechanicPackName.Should().Be("test_tower_wonder");
    }
}
