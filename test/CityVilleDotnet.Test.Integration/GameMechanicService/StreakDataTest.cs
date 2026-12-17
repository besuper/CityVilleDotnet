using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// test_loot_powerstation: 10 goods, active 3600, +1 energy up to 1, supply table gives 7 coins
[Collection("Database")]
public class StreakDataTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static StreakDataRequest CreateSupplyRequest()
    {
        return new StreakDataRequest
        {
            ObjectId = 42,
            GameMode = "GMPlay",
            ExtraData = new Dictionary<string, object> { ["action"] = "supply" }
        };
    }

    private async Task<Player> SeedPlayer(WorldObject station)
    {
        var player = Faker.Player(world: Faker.World(objects: [station]));
        player.SetGoods(100);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private async Task<Player> LoadPlayer(Guid playerId)
    {
        return await Context.Set<Player>().AsNoTracking().FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StreakData_SupplyIncreasesEnergy_RollsSupplyTable()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var station = Faker.WorldObject(itemName: "test_loot_powerstation", className: BuildingClassType.PowerStation, worldFlatId: 42);
        var player = await SeedPlayer(station);

        var response = await new StreakData(Context).HandlePacket(CreateSupplyRequest(), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var storedPlayer = await LoadPlayer(player.Id);

        storedPlayer.Goods.Should().Be(90);
        storedPlayer.Gold.Should().Be(player.Gold + 7);
        storedPlayer.RollCounter.Should().Be(1);
    }

    [Fact]
    public async Task StreakData_SupplyAtMaxEffect_DoesNotRoll()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var station = Faker.WorldObject(itemName: "test_loot_powerstation", className: BuildingClassType.PowerStation, worldFlatId: 42);
        station.Supply(7, [1, 1], 1);
        var player = await SeedPlayer(station);
        time.Advance(TimeSpan.FromHours(2));

        var response = await new StreakData(Context).HandlePacket(CreateSupplyRequest(), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var storedPlayer = await LoadPlayer(player.Id);

        storedPlayer.Goods.Should().Be(90);
        storedPlayer.Gold.Should().Be(player.Gold);
        storedPlayer.RollCounter.Should().Be(0);
    }
}
