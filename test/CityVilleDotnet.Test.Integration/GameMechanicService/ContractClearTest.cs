using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// The contracts take 82.8s to grow and wither after 3 * 82.8s = 248.4s
[Collection("Database")]
public class ContractClearTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int ObjectId = 5;

    private async Task<Player> SaveBuilding(string itemName, BuildingClassType className, string? contractName, WorldObjectState state, int elapsedSeconds)
    {
        var building = Faker.WorldObject(itemName: itemName, className: className, contractName: contractName, state: state, plantTime: ServerUtils.GetCurrentTime() - elapsedSeconds * 1000.0, worldFlatId: ObjectId);
        var player = Faker.Player(world: Faker.World(objects: [building]));
        player.SetGold(1000);
        player.SetGoods(200);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private Task<ASObject> Clear(Guid playerId, string gameMode = "GMPlay")
    {
        return new ContractClear(Context).HandlePacket([ObjectId, "contractClear", gameMode, new ASObject { ["operation"] = "clear" }], playerId, TestContext.Current.CancellationToken);
    }

    private Task<Player> LoadPlayer(Guid id)
    {
        Context.ChangeTracker.Clear();

        return Context.Set<Player>().AsNoTracking().Include(x => x.Worlds).ThenInclude(x => x.Objects).FirstAsync(x => x.Id == id, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("test_goods_truck", BuildingClassType.Truck, "test_goods_truck_contract", 1000, 275)]
    [InlineData("test_clear_plane", BuildingClassType.Airplane, "test_clear_plane_contract", 1050, 200)]
    public async Task ContractClear_Withered_RefundsHalfAndFreesTheVehicle(string itemName, BuildingClassType className, string contractName, int expectedGold, int expectedGoods)
    {
        var player = await SaveBuilding(itemName, className, contractName, WorldObjectState.Planted, 300);

        var response = await Clear(player.Id);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.Gold.Should().Be(expectedGold);
        storedPlayer.Goods.Should().Be(expectedGoods);

        var building = storedPlayer.GetWorld().Objects.Single();
        building.State.Should().Be(WorldObjectState.Plowed);
        building.ContractName.Should().BeNull();
        building.PlantTime.Should().BeNull();
    }

    [Theory]
    [InlineData("test_goods_truck_contract", WorldObjectState.Planted, 100)]
    [InlineData(null, WorldObjectState.Plowed, 300)]
    public async Task ContractClear_NotWithered_ForcesReloadWithoutRefund(string? contractName, WorldObjectState state, int elapsedSeconds)
    {
        var player = await SaveBuilding("test_goods_truck", BuildingClassType.Truck, contractName, state, elapsedSeconds);

        var response = await Clear(player.Id);

        response["errorType"].Should().Be((int)GameErrorType.ForceReload);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.Goods.Should().Be(200);

        var building = storedPlayer.GetWorld().Objects.Single();
        building.State.Should().Be(state);
        building.ContractName.Should().Be(contractName);
    }

    [Fact]
    public async Task ContractClear_GameModeWithoutMechanic_Throws()
    {
        var player = await SaveBuilding("test_goods_truck", BuildingClassType.Truck, "test_goods_truck_contract", WorldObjectState.Planted, 300);

        var act = () => Clear(player.Id, "GMPlant");

        await act.Should().ThrowAsync<Exception>().WithMessage("No contractClear mechanic found*");
    }
}
