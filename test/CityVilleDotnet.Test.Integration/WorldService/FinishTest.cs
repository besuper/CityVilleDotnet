using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.GlobalTableOverride;
using CityVilleDotnet.Factory.MapRect;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class FinishTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private WorldObject CreateBridgeConstructionSite(int x, int y)
    {
        var building = Faker.WorldObject(itemName: "test_bridge_expansion", className: BuildingClassType.Bridge, x: x, y: y);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();

        return building;
    }

    private const int WonderId = 1;

    private static FinishRequest CreateFinishRequest(int id)
    {
        return new FinishRequest
        {
            Building = new BuildingFinishRequest
            {
                Id = id
            }
        };
    }

    [Fact]
    public async Task Finish_BridgeWithGrantedExpansions_AddsMapRect()
    {
        var building = CreateBridgeConstructionSite(10, 20);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(building.WorldFlatId);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var mapRect = await Context.Set<MapRect>().FirstOrDefaultAsync(m => m.X == -12 && m.Y == -48, TestContext.Current.CancellationToken);

        mapRect.Should().NotBeNull();
        mapRect.Width.Should().Be(12);
        mapRect.Height.Should().Be(12);

        var updatedObj = await Context.Set<WorldObject>().FirstAsync(o => o.Id == building.Id, TestContext.Current.CancellationToken);

        updatedObj.ItemName.Should().Be("test_bridge_expansion");
    }

    [Fact]
    public async Task Finish_BridgeWithGrantedExpansions_IntersectingTerritory_DoesNotAddMapRect()
    {
        var existingRect = Faker.MapRect(x: -6, y: -42, width: 12, height: 12);
        var building = CreateBridgeConstructionSite(10, 20);
        var world = Faker.World(mapRects: [existingRect], objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(building.WorldFlatId);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var mapRects = await Context.Set<MapRect>().ToListAsync(TestContext.Current.CancellationToken);

        mapRects.Should().HaveCount(1);
        mapRects[0].X.Should().Be(-6);
        mapRects[0].Y.Should().Be(-42);
    }

    [Fact]
    public async Task Finish_InventoryBuildGate_ConsumesGateItems()
    {
        var building = Faker.WorldObject(itemName: "test_gated_building", className: BuildingClassType.Municipal, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);
        user.AddItem("test_gate_material", 2);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(building.WorldFlatId);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.HasItem("test_gate_material").Should().BeFalse();
    }

    [Fact]
    public async Task Finish_BuildGateUnlockedByValidator_FinishesWithoutGateItems()
    {
        var previousExperiments = GameSettingsManager.Instance.GetExperiments();
        GameSettingsManager.Instance.LoadExperiments(new Dictionary<string, int> { ["test_watercrops_main"] = 3 });

        try
        {
            var building = Faker.WorldObject(itemName: "test_watercrops_building", className: BuildingClassType.Municipal, x: 10, y: 20);
            building.SetAsConstructionSite("construction_3x3_2stage", 2);
            building.AddConstructionStage();
            building.AddConstructionStage();
            var world = Faker.World(objects: [building]);
            var user = Faker.Player(world: world);
            user.SetLevel(25);
            user.AddItem("test_gate_material", 2);

            await Context.AddAsync(user, TestContext.Current.CancellationToken);
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

            var handler = new Finish(Context);
            var request = CreateFinishRequest(building.WorldFlatId);

            var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

            response["errorType"].Should().Be(0);

            var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
            player.CountInventoryItem("test_gate_material").Should().Be(2);

            var updatedObj = await Context.Set<WorldObject>().FirstAsync(o => o.Id == building.Id, TestContext.Current.CancellationToken);
            updatedObj.ItemName.Should().Be("test_watercrops_building");
        }
        finally
        {
            GameSettingsManager.Instance.LoadExperiments(previousExperiments);
        }
    }

    [Fact]
    public async Task Finish_ItemWithoutGrantedExpansions_DoesNotAddMapRect()
    {
        var building = Faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_4stage", 4);

        for (var stage = 0; stage < 4; stage++)
            building.AddConstructionStage();

        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);
        var request = CreateFinishRequest(building.WorldFlatId);

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var mapRects = await Context.Set<MapRect>().ToListAsync(TestContext.Current.CancellationToken);

        mapRects.Should().BeEmpty();
    }

    [Fact]
    public async Task Finish_Corporation_StartsHarvestEndTimer()
    {
        var startTime = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        ServerUtils.TimeProvider = new FakeTimeProvider(startTime);
        var building = Faker.WorldObject(itemName: "test_corporation", className: BuildingClassType.Corporation, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(building.WorldFlatId), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        building.ItemName.Should().Be("test_corporation");
        building.HarvestEndTime.Should().Be(startTime.UtcDateTime.AddSeconds(600));
    }

    [Fact]
    public async Task Finish_Bridge_SetsCompletedBridgeFlag()
    {
        var building = CreateBridgeConstructionSite(10, 20);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(building.WorldFlatId), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.Flags).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Flags.Should().ContainSingle(x => x.Name == "completed_bridge" && x.Value == 1);
    }

    [Fact]
    public async Task Finish_NotABridge_DoesNotSetCompletedBridgeFlag()
    {
        var building = Faker.WorldObject(itemName: "test_corporation", className: BuildingClassType.Corporation, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(building.WorldFlatId), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.Flags).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Flags.Should().BeEmpty();
    }

    // test_drawbridge_construction rolls test_bridge_coupon_table: a not_spawnable coupon at 100%
    [Fact]
    public async Task Finish_DrawbridgeSite_BuildsDrawbridgeAndGivesCoupon()
    {
        var world = Faker.World();
        world.AddDrawbridgeSite();
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(world.Objects.Single(o => o.TargetBuildingName == "mun_drawbridge").WorldFlatId), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var player = await Context.Set<Player>().Include(x => x.Coupons).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.HasCoupon("test_bridge_coupon").Should().BeTrue();

        var drawbridge = await Context.Set<WorldObject>().FirstAsync(o => o.X == 56 && o.Y == -93 && EF.Property<int?>(o, "WorldId") == world.Id, TestContext.Current.CancellationToken);
        drawbridge.ItemName.Should().Be("mun_drawbridge");
    }

    [Fact]
    public async Task Finish_ConstructionWithBuildTables_RemovesOnlyTablesOfTheSite()
    {
        var building = Faker.WorldObject(itemName: "test_build_table_bus", className: BuildingClassType.Municipal, x: 10, y: 20, worldFlatId: 7);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        var user = Faker.Player(world: Faker.World(objects: [building]));
        user.AddItem("test_gate_material", 2);
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "8"));
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "qm_test_global_table"));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(building.WorldFlatId), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var overrides = await GetOverrides(user.Id);

        overrides.Select(x => x.Source).Should().BeEquivalentTo(new[] { "8", "qm_test_global_table" });
    }

    [Fact]
    public async Task Finish_ConstructionNotComplete_KeepsBuildTables()
    {
        var building = Faker.WorldObject(itemName: "test_build_table_bus", className: BuildingClassType.Municipal, x: 10, y: 20, worldFlatId: 7);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        var user = Faker.Player(world: Faker.World(objects: [building]));
        user.GlobalTableOverrides.Add(Faker.GlobalTableOverride(keyword: "Business", table: "test_global_a_table", source: "7"));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Finish(Context);

        var response = await handler.HandlePacket(CreateFinishRequest(building.WorldFlatId), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)GameErrorType.ForceReload);
        (await GetOverrides(user.Id)).Should().ContainSingle(x => x.Source == "7");
    }

    private async Task<List<GlobalTableOverride>> GetOverrides(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>()
            .Where(x => x.Id == playerId)
            .SelectMany(x => x.GlobalTableOverrides)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    private async Task<Player> SaveFinishedWonderSite(params string[] coupons)
    {
        var wonder = Faker.WorldObject(itemName: "test_wonder", className: BuildingClassType.Wonder, x: 10, y: 20, worldFlatId: WonderId);
        wonder.SetAsConstructionSite("construction_3x3_2stage", 2);
        wonder.AddConstructionStage();
        wonder.AddConstructionStage();
        var player = Faker.Player(world: Faker.World(objects: [wonder]));

        foreach (var coupon in coupons)
        {
            player.GiveCoupon(coupon);
        }

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    // test_wonder has a TimerCouponMechanic on onAddToWorld: a coupon named after the item is spent
    [Fact]
    public async Task Finish_WonderWithItemCoupon_SpendsTheCoupon()
    {
        var player = await SaveFinishedWonderSite("test_wonder", "test_wonder_coupon");

        await new Finish(Context).HandlePacket(CreateFinishRequest(WonderId), player.Id, TestContext.Current.CancellationToken);

        var coupons = await Context.Set<Player>().AsNoTracking().Where(x => x.Id == player.Id).SelectMany(x => x.Coupons).ToListAsync(TestContext.Current.CancellationToken);
        coupons.Should().ContainSingle().Which.Name.Should().Be("test_wonder_coupon");
    }

    [Fact]
    public async Task Finish_WonderWithoutCoupon_LeavesHarvestLoopReady()
    {
        var player = await SaveFinishedWonderSite();

        var response = await new Finish(Context).HandlePacket(CreateFinishRequest(WonderId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        var wonder = await Context.Set<WorldObject>().AsNoTracking().FirstAsync(x => x.ItemName == "test_wonder" && x.X == 10 && x.Y == 20, TestContext.Current.CancellationToken);
        wonder.ClassName.Should().Be(BuildingClassType.Wonder);
        wonder.HarvestLoopStartTime.Should().BeNull();
    }

    // test_crew_upgrade: gate "build" needs 4 crew members
    [Fact]
    public async Task Finish_CrewGateFilledWithCrewBonus_ConsumesBonusAndAddsCrew()
    {
        var building = Faker.WorldObject(itemName: "test_crew_upgrade", className: BuildingClassType.Municipal, x: 10, y: 20);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.AddConstructionStage();
        building.AddConstructionStage();
        building.AddCrewMember(null);
        var player = Faker.Player(world: Faker.World(objects: [building]));
        player.AddItem("crew_bonus", 5);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new Finish(Context).HandlePacket(CreateFinishRequest(building.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var crewMembers = await Context.Set<WorldObject>().AsNoTracking().Where(x => x.Id == building.Id).SelectMany(x => x.CrewMembers).ToListAsync(TestContext.Current.CancellationToken);
        var inventory = await Context.Set<Player>().AsNoTracking().Where(x => x.Id == player.Id).SelectMany(x => x.InventoryItems).ToListAsync(TestContext.Current.CancellationToken);

        crewMembers.Should().HaveCount(4);
        inventory.Should().ContainSingle(x => x.Name == "crew_bonus").Which.Amount.Should().Be(2);
    }
}
