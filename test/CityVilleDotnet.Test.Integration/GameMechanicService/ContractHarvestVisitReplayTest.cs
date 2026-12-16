using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.VisitorHelpOrder;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// test planes: harvest energy 1, test_cargo_plane_contract: cost 100, gives 70 coins
[Collection("Database")]
public class ContractHarvestVisitReplayTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string VisitorId = "11835";
    private const string OtherVisitorId = "22946";
    private const int PlaneId = 5;
    private const int OtherTargetId = 6;

    private async Task<Player> SavePlane(string itemName, bool grown, params VisitorHelpOrder[] orders)
    {
        var plane = Faker.WorldObject(itemName: itemName, className: BuildingClassType.Airplane, state: WorldObjectState.Plowed, worldFlatId: PlaneId);
        var player = Faker.Player(world: Faker.World(objects: [plane]));
        player.SetGold(100);
        player.PlantMechanicContract(plane, GameSettingsManager.Instance.GetItem(itemName)!, GameSettingsManager.Instance.GetItem("test_cargo_plane_contract")!);

        if (grown)
        {
            plane.SetFullGrown();
        }

        foreach (var order in orders)
        {
            player.AddVisitorHelpOrder(order);
        }

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    // Raw AMF params, to also cover the request mapping
    private Task<ASObject> Harvest(Guid playerId, string gameMode, string? visitorId = null)
    {
        var harvestParams = new ASObject { ["operation"] = "harvest", ["contractName"] = "test_cargo_plane_contract" };

        if (visitorId is not null)
        {
            harvestParams["visitorId"] = visitorId;
            harvestParams["objectId"] = PlaneId;
        }

        return new ContractHarvest(Context).HandlePacket([PlaneId, "contractHarvest", gameMode, harvestParams], playerId, TestContext.Current.CancellationToken);
    }

    private Task<Player> LoadPlayer(Guid id) => Context.Set<Player>().AsNoTracking()
        .Include(x => x.VisitorHelpOrders)
        .Include(x => x.Worlds)
        .ThenInclude(x => x.Objects)
        .FirstAsync(x => x.Id == id, TestContext.Current.CancellationToken);

    private static void ShouldNotBeHarvested(Player storedPlayer)
    {
        storedPlayer.Gold.Should().Be(0);
        storedPlayer.GetWorld().Objects.Should().ContainSingle().Which.ContractName.Should().Be("test_cargo_plane_contract");
    }

    [Theory]
    [InlineData("test_cargo_plane")]
    [InlineData("test_peep_plane")]
    [InlineData("test_friend_plane")]
    public async Task ContractHarvest_VisitReplay_HarvestsWithoutEnergyAndRemovesOrder(string itemName)
    {
        var player = await SavePlane(itemName, grown: true, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]));

        var response = await Harvest(player.Id, "visitReplayAction", VisitorId);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.Gold.Should().Be(70);
        storedPlayer.Energy.Should().Be(player.Energy);
        storedPlayer.VisitorHelpOrders.Should().BeEmpty();

        var storedPlane = storedPlayer.GetWorld().Objects.Should().ContainSingle().Subject;
        storedPlane.State.Should().Be(WorldObjectState.Plowed);
        storedPlane.ContractName.Should().BeNull();
    }

    [Fact]
    public async Task ContractHarvest_VisitReplay_KeepsOtherTargetsAndOtherVisitors()
    {
        var player = await SavePlane("test_cargo_plane", grown: true,
            Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId, OtherTargetId]),
            Faker.VisitorHelpOrder(senderId: OtherVisitorId, helpTargets: [PlaneId]));

        await Harvest(player.Id, "visitReplayAction", VisitorId);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.VisitorHelpOrders.Should().HaveCount(2);
        storedPlayer.VisitorHelpOrders.First(x => x.SenderId == VisitorId).HelpTargets.Should().Equal(OtherTargetId);
        storedPlayer.VisitorHelpOrders.First(x => x.SenderId == OtherVisitorId).HelpTargets.Should().Equal(PlaneId);
    }

    [Fact]
    public async Task ContractHarvest_VisitReplayWithoutHelpOnPlane_ThrowsAndKeepsContract()
    {
        var player = await SavePlane("test_cargo_plane", grown: true,
            Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [OtherTargetId]),
            Faker.VisitorHelpOrder(senderId: OtherVisitorId, helpTargets: [PlaneId]));

        var act = () => Harvest(player.Id, "visitReplayAction", VisitorId);

        await act.Should().ThrowAsync<Exception>().WithMessage("Can't find help order*");
        ShouldNotBeHarvested(await LoadPlayer(player.Id));
    }

    [Fact]
    public async Task ContractHarvest_VisitReplayNotGrown_ThrowsAndKeepsOrder()
    {
        var player = await SavePlane("test_cargo_plane", grown: false, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]));

        var act = () => Harvest(player.Id, "visitReplayAction", VisitorId);

        await act.Should().ThrowAsync<Exception>().WithMessage("*not ready to harvest");

        var storedPlayer = await LoadPlayer(player.Id);
        ShouldNotBeHarvested(storedPlayer);
        storedPlayer.VisitorHelpOrders.Should().ContainSingle().Which.HelpTargets.Should().Equal(PlaneId);
    }

    [Fact]
    public async Task ContractHarvest_OwnHarvestWithoutVisitorId_CostsEnergyAndKeepsOrder()
    {
        var player = await SavePlane("test_cargo_plane", grown: true, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]));

        await Harvest(player.Id, "GMPlay");

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.Gold.Should().Be(70);
        storedPlayer.Energy.Should().Be(player.Energy - 1);
        storedPlayer.VisitorHelpOrders.Should().ContainSingle();
    }
}
