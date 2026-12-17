using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Utils;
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

// test_cargo_plane_contract: 0.5 * 82800s = 41400s to grow, visit boost = 10% = 4140s
// test_cargo_plane_short_contract: 82.8s to grow, under the instant limit (3756s)
[Collection("Database")]
public class ContractBoostTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string VisitorId = "11835";
    private const string OtherVisitorId = "22946";
    private const int PlaneId = 5;
    private const int OtherTargetId = 6;

    private async Task<Player> SavePlane(string contractName, double plantTime, VisitorHelpOrder order, string itemName = "test_cargo_plane", WorldObjectState state = WorldObjectState.Planted)
    {
        var plane = Faker.WorldObject(itemName: itemName, className: BuildingClassType.Airplane, contractName: contractName, state: state, plantTime: plantTime, worldFlatId: PlaneId);
        var player = Faker.Player(world: Faker.World(objects: [plane]));
        player.AddVisitorHelpOrder(order);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    // Raw AMF params, to also cover the request mapping
    private Task<ASObject> Boost(Guid playerId, string contractName)
    {
        var boostParams = new ASObject
        {
            ["operation"] = "onVisitReplayAction",
            ["contractName"] = contractName,
            ["visitorId"] = VisitorId,
            ["objectId"] = PlaneId
        };

        return new ContractBoost(Context).HandlePacket([PlaneId, "contractBoost", "visitReplayAction", boostParams], playerId, TestContext.Current.CancellationToken);
    }

    private Task<Player> LoadPlayer(Guid id) => Context.Set<Player>().AsNoTracking()
        .Include(x => x.VisitorHelpOrders)
        .Include(x => x.Worlds)
        .ThenInclude(x => x.Objects)
        .FirstAsync(x => x.Id == id, TestContext.Current.CancellationToken);

    private async Task ShouldBeUnchanged(Player player, double plantTime)
    {
        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.VisitorHelpOrders.Should().ContainSingle().Which.HelpTargets.Should().Equal(player.VisitorHelpOrders.Single().HelpTargets);
        storedPlayer.GetWorld().Objects.Should().ContainSingle().Which.PlantTime!.Value.Should().BeApproximately(plantTime, 1);
    }

    [Fact]
    public async Task ContractBoost_LongContract_RemovesVisitBoostAndRedeemsTarget()
    {
        var plantTime = ServerUtils.GetCurrentTime();
        var player = await SavePlane("test_cargo_plane_contract", plantTime, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId, OtherTargetId]));

        var response = await Boost(player.Id, "test_cargo_plane_contract");

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.VisitorHelpOrders.Should().ContainSingle().Which.HelpTargets.Should().Equal(OtherTargetId);

        var storedPlane = storedPlayer.GetWorld().Objects.Should().ContainSingle().Subject;
        storedPlane.State.Should().Be(WorldObjectState.Planted);
        storedPlane.ContractName.Should().Be("test_cargo_plane_contract");
        storedPlane.PlantTime!.Value.Should().BeApproximately(plantTime - 4_140_000, 1);
        storedPlane.CanHarvest().Should().BeFalse();
    }

    [Theory]
    [InlineData("test_cargo_plane_short_contract", 0)]
    [InlineData("test_cargo_plane_contract", 41_400 - 4_000)]
    public async Task ContractBoost_ShortContractOrAlmostGrown_BecomesGrownAndRemovesEmptyOrder(string contractName, int elapsedSeconds)
    {
        var player = await SavePlane(contractName, ServerUtils.GetCurrentTime() - elapsedSeconds * 1000.0, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]));

        await Boost(player.Id, contractName);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.VisitorHelpOrders.Should().BeEmpty();

        var storedPlane = storedPlayer.GetWorld().Objects.Should().ContainSingle().Subject;
        storedPlane.State.Should().Be(WorldObjectState.Grown);
        storedPlane.ContractName.Should().Be(contractName);
        storedPlane.CanHarvest().Should().BeTrue();
    }

    [Fact]
    public async Task ContractBoost_WithoutHelpOfVisitor_ThrowsAndKeepsPlantTime()
    {
        var plantTime = ServerUtils.GetCurrentTime();
        var player = await SavePlane("test_cargo_plane_contract", plantTime, Faker.VisitorHelpOrder(senderId: OtherVisitorId, helpTargets: [PlaneId]));

        var act = () => Boost(player.Id, "test_cargo_plane_contract");

        await act.Should().ThrowAsync<Exception>().WithMessage("Can't find help order*");
        await ShouldBeUnchanged(player, plantTime);
    }

    [Fact]
    public async Task ContractBoost_NotPlanted_ThrowsAndKeepsOrder()
    {
        var plantTime = ServerUtils.GetCurrentTime();
        var player = await SavePlane("test_cargo_plane_contract", plantTime, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]), state: WorldObjectState.Grown);

        var act = () => Boost(player.Id, "test_cargo_plane_contract");

        await act.Should().ThrowAsync<Exception>().WithMessage("No contract to boost*");
        await ShouldBeUnchanged(player, plantTime);
    }

    [Fact]
    public async Task ContractBoost_PlaneWithoutMechanic_ThrowsAndKeepsOrder()
    {
        var plantTime = ServerUtils.GetCurrentTime();
        var player = await SavePlane("test_cargo_plane_contract", plantTime, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]), itemName: "test_peep_plane");

        var act = () => Boost(player.Id, "test_cargo_plane_contract");

        await act.Should().ThrowAsync<Exception>().WithMessage("No contractBoost mechanic*");
        await ShouldBeUnchanged(player, plantTime);
    }
}
