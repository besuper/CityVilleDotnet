using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Traveler;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// See test_vacation_plane and test_destination (2 seats, 3 cash each) in TestData/gameSettings.xml
[Collection("Database")]
public class BuyTravelerTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private async Task<Player> SeedPlayer(string itemName, int travelers = 0)
    {
        var plane = Faker.WorldObject(itemName: itemName, className: BuildingClassType.Airplane, contractName: "test_destination", state: WorldObjectState.Planted, worldFlatId: 5);

        for (var i = 0; i < travelers; i++)
        {
            plane.AddTraveler(Faker.Traveler());
        }

        var player = Faker.Player(world: Faker.World(objects: [plane]));
        player.SetCash(10);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private async Task AssertState(Player player, int cash, int travelers)
    {
        Context.ChangeTracker.Clear();

        var storedPlayer = await Context.Set<Player>().AsNoTracking()
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Travelers)
            .FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Cash.Should().Be(cash);
        storedPlayer.GetWorld().Objects.Single().Travelers.Should().HaveCount(travelers);
    }

    [Fact]
    public async Task BuyTraveler_PlantedPlane_SavesTravelerAndRemovesCash()
    {
        var player = await SeedPlayer("test_vacation_plane");

        var response = await new BuyTraveler(Context).HandlePacket(new BuyTravelerRequest { ObjectId = 5, GameMode = "IncrementField" }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        await AssertState(player, 7, 1);
    }

    [Fact]
    public async Task BuyTraveler_FullPlane_ThrowsAndKeepsState()
    {
        var player = await SeedPlayer("test_vacation_plane", travelers: 2);

        var act = () => new BuyTraveler(Context).HandlePacket(new BuyTravelerRequest { ObjectId = 5, GameMode = "IncrementField" }, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
        await AssertState(player, 10, 2);
    }

    [Fact]
    public async Task BuyTraveler_BuildingWithoutMechanic_ThrowsAndKeepsState()
    {
        var player = await SeedPlayer("test_launchpad");

        var act = () => new BuyTraveler(Context).HandlePacket(new BuyTravelerRequest { ObjectId = 5, GameMode = "IncrementField" }, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
        await AssertState(player, 10, 0);
    }
}
