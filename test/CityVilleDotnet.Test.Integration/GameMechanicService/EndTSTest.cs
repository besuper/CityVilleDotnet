using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// test_end_ts_deco: harvestLoopConfig timerDuration 86400, no energy cost, 50 coins
[Collection("Database")]
public class EndTSTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task EndTS_NoTimer_SavesRewardsAndTimer()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var player = await SeedPlayer("test_end_ts_deco");
        var goldBefore = player.Gold;
        var energyBefore = player.Energy;
        Context.ChangeTracker.Clear();

        var response = await Harvest(player.Id);

        response["errorType"].Should().Be(0);

        var stored = await LoadPlayer(player.Id);
        stored.Gold.Should().Be(goldBefore + 50);
        stored.Energy.Should().Be(energyBefore);
        stored.RollCounter.Should().Be(player.RollCounter + 1);
        stored.GetWorld().Objects.Single().HarvestEndTime.Should().Be(StartTime.UtcDateTime.AddSeconds(86400));
    }

    [Fact]
    public async Task EndTS_TempId_HarvestsObject()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var player = await SeedPlayer("test_end_ts_deco", tempId: 16777218);
        Context.ChangeTracker.Clear();

        var response = await Harvest(player.Id, 16777218);

        response["errorType"].Should().Be(0);
        (await LoadPlayer(player.Id)).GetWorld().Objects.Single().HarvestEndTime.Should().Be(StartTime.UtcDateTime.AddSeconds(86400));
    }

    [Fact]
    public async Task EndTS_TimerNotFinished_ThrowsWithoutRewards()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var player = await SeedPlayer("test_end_ts_deco");
        var goldBefore = player.Gold;

        await Harvest(player.Id);
        time.Advance(TimeSpan.FromHours(23));

        var act = () => Harvest(player.Id);

        await act.Should().ThrowAsync<Exception>().WithMessage("*not finished*");

        var stored = await LoadPlayer(player.Id);
        stored.Gold.Should().Be(goldBefore + 50);
        stored.GetWorld().Objects.Single().HarvestEndTime.Should().Be(StartTime.UtcDateTime.AddSeconds(86400));
    }

    [Fact]
    public async Task EndTS_TimerFinished_HarvestsAgainAndRestartsTimer()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var player = await SeedPlayer("test_end_ts_deco");
        var goldBefore = player.Gold;

        await Harvest(player.Id);
        time.Advance(TimeSpan.FromHours(24));

        var response = await Harvest(player.Id);

        response["errorType"].Should().Be(0);

        var stored = await LoadPlayer(player.Id);
        stored.Gold.Should().Be(goldBefore + 100);
        stored.GetWorld().Objects.Single().HarvestEndTime.Should().Be(StartTime.UtcDateTime.AddSeconds(172800));
    }

    [Fact]
    public async Task EndTS_KeywordQuest_ProgressesKeywordTasks()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var quest = Faker.Quest(name: "qm_test_keywords", length: 3);
        var player = await SeedPlayer("test_end_ts_deco", quest: quest);

        await Harvest(player.Id);

        quest.Progress.Should().Equal(1, 1, 0);
    }

    [Theory]
    [InlineData("test_end_ts_vault")]
    [InlineData("test_skyscraper")]
    public async Task EndTS_UnsupportedMechanic_ThrowsWithoutRewards(string itemName)
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var player = await SeedPlayer(itemName);
        var goldBefore = player.Gold;

        var act = () => Harvest(player.Id);

        await act.Should().ThrowAsync<Exception>().WithMessage("*is not supported");

        var stored = await LoadPlayer(player.Id);
        stored.Gold.Should().Be(goldBefore);
        stored.GetWorld().Objects.Single().HarvestEndTime.Should().BeNull();
    }

    private async Task<Player> SeedPlayer(string itemName, int tempId = -1, Quest? quest = null)
    {
        var obj = Faker.WorldObject(itemName: itemName, className: BuildingClassType.Decoration, tempId: tempId, worldFlatId: 42);
        var player = Faker.Player(world: Faker.World(objects: [obj]));

        if (quest is not null)
        {
            player.Quests.Add(quest);
        }

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return player;
    }

    private async Task<ASObject> Harvest(Guid playerId, int objectId = 42)
    {
        var handler = new EndTS(Context, new ConfigurationBuilder().Build());

        return await handler.HandlePacket(new EndTSRequest { ObjectId = objectId }, playerId, TestContext.Current.CancellationToken);
    }

    private async Task<Player> LoadPlayer(Guid playerId)
    {
        return await Context.Set<Player>()
            .AsNoTracking()
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects)
            .FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);
    }
}
