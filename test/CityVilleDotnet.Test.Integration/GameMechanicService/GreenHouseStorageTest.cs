using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// See test_greenhouse (numCrop 8) and test_greenhouse_contract (cost 41) in TestData/gameSettings.xml: 41 * 8 = 328 coins
[Collection("Database")]
public class GreenHouseStorageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData(null, WorldObjectState.Plowed)]
    [InlineData("test_greenhouse_contract", WorldObjectState.Planted)]
    public async Task GreenHouseStorage_CatalogPurchase_PlantsContractAndChargesEveryCrop(string? currentContract, WorldObjectState currentState)
    {
        var greenHouse = Faker.WorldObject(itemName: "test_greenhouse", className: BuildingClassType.GreenHouse, contractName: currentContract, state: currentState, worldFlatId: 42);
        var player = Faker.Player(world: Faker.World(objects: [greenHouse]));
        player.AddCoins(1000);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new GreenHouseStorageRequest
        {
            ObjectId = 42,
            Action = "catalogPurchase",
            ExtraData = new Dictionary<string, object> { ["plotname"] = "test_greenhouse_contract", ["multiplier"] = 8 }
        };

        var response = await new GreenHouseStorage(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        var savedPlayer = await Context.Set<Player>().FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        savedPlayer.Gold.Should().Be(player.Gold - 328);

        var savedGreenHouse = await Context.Set<WorldObject>().FirstAsync(x => x.Id == greenHouse.Id, TestContext.Current.CancellationToken);
        savedGreenHouse.ItemName.Should().Be("test_greenhouse");
        savedGreenHouse.ContractName.Should().Be("test_greenhouse_contract");
        savedGreenHouse.State.Should().Be(WorldObjectState.Planted);
        savedGreenHouse.PlantTime.Should().NotBeNull();
    }
}
