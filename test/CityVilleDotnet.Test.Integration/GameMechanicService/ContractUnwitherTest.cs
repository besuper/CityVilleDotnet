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

// test_cargo_plane_short_contract: 82.8s to grow, withers after 3 * 82.8s = 248.4s
[Collection("Database")]
public class ContractUnwitherTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string VisitorId = "11835";
    private const string OtherVisitorId = "22946";
    private const int PlaneId = 5;
    private const int OtherTargetId = 6;

    private async Task<Player> SavePlane(string contractName, double plantTime, VisitorHelpOrder order)
    {
        var plane = Faker.WorldObject(itemName: "test_cargo_plane", className: BuildingClassType.Airplane, contractName: contractName, state: WorldObjectState.Planted, plantTime: plantTime, worldFlatId: PlaneId);
        var player = Faker.Player(world: Faker.World(objects: [plane]));
        player.AddVisitorHelpOrder(order);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    // Raw AMF params, to also cover the request mapping
    private Task<ASObject> Unwither(Guid playerId, string contractName)
    {
        var unwitherParams = new ASObject
        {
            ["operation"] = "onVisitReplayAction",
            ["contractName"] = contractName,
            ["visitorId"] = VisitorId,
            ["objectId"] = PlaneId
        };

        return new ContractUnwither(Context).HandlePacket([PlaneId, "contractUnwither", "visitReplayAction", unwitherParams], playerId, TestContext.Current.CancellationToken);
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
    public async Task ContractUnwither_WitheredContract_BecomesHarvestableAndRedeemsTarget()
    {
        var player = await SavePlane("test_cargo_plane_short_contract", ServerUtils.GetCurrentTime() - 300_000, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId, OtherTargetId]));
        player.GetWorld().Objects.Single().IsWithered().Should().BeTrue();

        var response = await Unwither(player.Id, "test_cargo_plane_short_contract");

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.VisitorHelpOrders.Should().ContainSingle().Which.HelpTargets.Should().Equal(OtherTargetId);

        var storedPlane = storedPlayer.GetWorld().Objects.Should().ContainSingle().Subject;
        storedPlane.ContractName.Should().Be("test_cargo_plane_short_contract");
        storedPlane.IsWithered().Should().BeFalse();
        storedPlane.CanHarvest().Should().BeTrue();
    }

    [Fact]
    public async Task ContractUnwither_LastTarget_RemovesOrder()
    {
        var player = await SavePlane("test_cargo_plane_short_contract", ServerUtils.GetCurrentTime() - 300_000, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]));

        await Unwither(player.Id, "test_cargo_plane_short_contract");

        (await LoadPlayer(player.Id)).VisitorHelpOrders.Should().BeEmpty();
    }

    [Fact]
    public async Task ContractUnwither_WithoutHelpOfVisitor_ThrowsAndKeepsPlantTime()
    {
        var plantTime = ServerUtils.GetCurrentTime() - 300_000;
        var player = await SavePlane("test_cargo_plane_short_contract", plantTime, Faker.VisitorHelpOrder(senderId: OtherVisitorId, helpTargets: [PlaneId]));

        var act = () => Unwither(player.Id, "test_cargo_plane_short_contract");

        await act.Should().ThrowAsync<Exception>().WithMessage("Can't find help order*");
        await ShouldBeUnchanged(player, plantTime);
    }

    // test_cargo_plane_contract never withers
    [Theory]
    [InlineData("test_cargo_plane_short_contract", 100)]
    [InlineData("test_cargo_plane_contract", 500_000)]
    public async Task ContractUnwither_NotWithered_ThrowsAndKeepsOrder(string contractName, int elapsedSeconds)
    {
        var plantTime = ServerUtils.GetCurrentTime() - elapsedSeconds * 1000.0;
        var player = await SavePlane(contractName, plantTime, Faker.VisitorHelpOrder(senderId: VisitorId, helpTargets: [PlaneId]));

        var act = () => Unwither(player.Id, contractName);

        await act.Should().ThrowAsync<Exception>().WithMessage("No withered contract*");
        await ShouldBeUnchanged(player, plantTime);
    }
}
