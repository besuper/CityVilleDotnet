using AwesomeAssertions;
using CityVilleDotnet.Api.Services.FarmService;
using CityVilleDotnet.Api.Services.QuestService;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Api.Services.VisitorService;
using CityVilleDotnet.Api.Services.WorldService;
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
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Integration.QuestService;

[Collection("Database")]
public class QuestScenarioTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int SiteId = 2;

    [Fact]
    public async Task PopulationQuest_BuildReloadAndSell_FollowsPopulation()
    {
        var player = await SavePlayerAsync(CreatePlayerWithHouseAndSite());

        var startData = await StartQuestAsync(player, "qm_test_castle");
        startData["incrementalPopulation"].Should().Be(100);

        await FinishAsync(player, SiteId);
        (await GetQuestAsync(player, "qm_test_castle")).Progress.Should().Equal(0, 0, 0, 100);

        await SeeQuestsAsync(player);
        await InitUserAsync(player);

        var reloadedData = GetExtraData(await PingAsync(player), "qm_test_castle");
        reloadedData["incrementalPopulation"].Should().Be(100);
        (await GetQuestAsync(player, "qm_test_castle")).Progress.Should().Equal(1, 0, 0, 100);

        await SellAsync(player, SiteId);
        await PingAsync(player);

        (await GetQuestAsync(player, "qm_test_castle")).Progress.Should().Equal(1, 0, 0, 0);
    }

    [Fact]
    public async Task PopulationQuest_TravelToDowntownAndBack_KeepsProgress()
    {
        var newPlayer = CreatePlayerWithHouseAndSite();
        newPlayer.AddWorld(Faker.World(population: 500, type: WorldType.Downtown));
        var player = await SavePlayerAsync(newPlayer);
        await StartQuestAsync(player, "qm_test_castle");
        await FinishAsync(player, SiteId);

        await OpenWorldAsync(player, WorldType.Downtown);
        await PingAsync(player);

        var downtownQuest = await GetQuestAsync(player, "qm_test_castle");
        downtownQuest.Progress[3].Should().Be(100);
        downtownQuest.ExtraData.Should().ContainSingle();
        downtownQuest.GetExtraData("incrementalPopulation", "world_downtown").Should().Be(400);

        await OpenWorldAsync(player, WorldType.Main);
        await PingAsync(player);

        var mainQuest = await GetQuestAsync(player, "qm_test_castle");
        mainQuest.Progress[3].Should().Be(100);
        mainQuest.ExtraData.Should().ContainSingle();
        mainQuest.GetExtraData("incrementalPopulation", "world_main").Should().Be(100);
    }

    [Fact]
    public async Task PopulationQuest_StartedBeforeStartValuesWereStored_KeepsProgressAfterLogin()
    {
        var newPlayer = Faker.Player(world: Faker.World(population: 400));
        var quest = Faker.Quest(name: "qm_test_castle", length: 4);
        quest.Progress[3] = 150;
        newPlayer.Quests.Add(quest);
        var player = await SavePlayerAsync(newPlayer);

        await InitUserAsync(player);
        await PingAsync(player);

        var updatedQuest = await GetQuestAsync(player, "qm_test_castle");
        updatedQuest.Progress.Should().Equal(0, 0, 0, 150);
        updatedQuest.GetExtraData("incrementalPopulation", "world_main").Should().Be(250);
    }

    [Fact]
    public async Task PopulationQuest_StartedAsSequel_IgnoresPopulationOwnedBefore()
    {
        var player = await SavePlayerAsync(CreatePlayerWithHouseAndSite());
        await StartQuestAsync(player, "qm_test_castle_intro");

        await SeeQuestsAsync(player);
        await PingAsync(player);
        await FinishAsync(player, SiteId);

        (await GetQuestAsync(player, "qm_test_castle_intro")).QuestType.Should().Be(QuestType.Completed);
        (await GetQuestAsync(player, "qm_test_castle")).Progress.Should().Equal(0, 0, 0, 100);
    }

    [Fact]
    public async Task ExpansionQuest_ExpandCity_OnlyCountsTheNewExpansion()
    {
        var newPlayer = Faker.Player();
        newPlayer.IncrementExpansionsPurchased();
        newPlayer.IncrementExpansionsPurchased();
        newPlayer.AddItem("free_expansions");
        var player = await SavePlayerAsync(newPlayer);

        var startData = await StartQuestAsync(player, "qm_test_city_birthday");
        startData["incrementalExpansion"].Should().Be(2);

        var request = new ExpandCityRequest
        {
            ItemName = "expansion_18x18",
            Coordinates = new ExpandCityCoordinates { X = 40, Y = 40 },
            Trees = []
        };
        var response = await new ExpandCity(Context, NullLogger<ExpandCity>.Instance).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);
        EndRequest(response);
        await InitUserAsync(player);
        await PingAsync(player);

        (await GetQuestAsync(player, "qm_test_city_birthday")).Progress.Should().Equal(0, 0, 1);
    }

    [Fact]
    public async Task LevelQuest_LevelUpFromAnotherQuestReward_CountsTheLevel()
    {
        var newPlayer = Faker.Player();
        newPlayer.SetLevel(2);
        var player = await SavePlayerAsync(newPlayer);

        var startData = await StartQuestAsync(player, "qm_test_stock_levels");
        startData["oldLevel"].Should().Be(2);
        startData["total"].Should().Be(1);
        await StartQuestAsync(player, "qm_test_xp_reward");

        await SeeQuestsAsync(player);
        await PingAsync(player);

        (await GetQuestAsync(player, "qm_test_xp_reward")).QuestType.Should().Be(QuestType.Completed);
        (await GetQuestAsync(player, "qm_test_stock_levels")).Progress.Should().Equal(1, 0, 1);
    }

    [Fact]
    public async Task VisitQuest_VisitNeighbors_SameNeighborOnlyCountsAgainAfterTwelveHours()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero));
        ServerUtils.TimeProvider = time;
        var player = await SavePlayerAsync(Faker.Player());
        var alice = await SavePlayerAsync(Faker.Player());
        var bob = await SavePlayerAsync(Faker.Player());
        await BefriendAsync(player, alice);
        await BefriendAsync(player, bob);
        await StartQuestAsync(player, "qm_test_rafting");

        await VisitAsync(player, alice);
        time.Advance(TimeSpan.FromHours(1));
        await VisitAsync(player, alice);
        (await GetQuestAsync(player, "qm_test_rafting")).Progress.Should().Equal(0, 0, 1, 0);

        await VisitAsync(player, bob);
        (await GetQuestAsync(player, "qm_test_rafting")).Progress.Should().Equal(0, 0, 2, 0);

        time.Advance(TimeSpan.FromHours(12));
        await VisitAsync(player, alice);

        var quest = await GetQuestAsync(player, "qm_test_rafting");
        quest.Progress.Should().Equal(0, 0, 3, 0);
        quest.ExtraData.Should().HaveCount(2);

        var visits = GetExtraData(await PingAsync(player), "qm_test_rafting")["neighborsVisited"].Should().BeOfType<ASObject>().Subject;
        visits[alice.Snuid.ToString()].Should().Be((int)time.GetUtcNow().ToUnixTimeSeconds());
        visits[bob.Snuid.ToString()].Should().Be((int)time.GetUtcNow().AddHours(-12).ToUnixTimeSeconds());
    }

    [Fact]
    public async Task NeighborQuest_AddTwoNeighbors_CompletesAndUnlocksReward()
    {
        var player = await SavePlayerAsync(Faker.Player());
        var alice = await SavePlayerAsync(Faker.Player());
        var bob = await SavePlayerAsync(Faker.Player());
        var carol = await SavePlayerAsync(Faker.Player());
        await BefriendAsync(player, alice);
        await StartQuestAsync(player, "qm_test_neighbor_gate");

        var extraData = GetExtraData(await PingAsync(player), "qm_test_neighbor_gate");
        extraData["neighbors"].Should().BeOfType<List<object?>>().Which.Should().ContainSingle().Which.Should().Be(alice.Snuid.ToString());
        (await GetQuestAsync(player, "qm_test_neighbor_gate")).Progress.Should().Equal(0);

        await BefriendAsync(player, bob);
        await PingAsync(player);
        (await GetQuestAsync(player, "qm_test_neighbor_gate")).Progress.Should().Equal(1);

        await BefriendAsync(player, carol);
        await PingAsync(player);

        var quest = await GetQuestAsync(player, "qm_test_neighbor_gate");
        quest.Progress.Should().Equal(2);
        quest.QuestType.Should().Be(QuestType.Completed);

        var updatedPlayer = await Context.Set<Player>().AsNoTracking().Include(x => x.SeenFlags).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        updatedPlayer.HasSeenFlag("qux_test_bookstore").Should().BeTrue();
    }

    [Fact]
    public async Task NeighborQuest_NoNeighborAtStart_CountsTheFirstOne()
    {
        var player = await SavePlayerAsync(Faker.Player());
        var alice = await SavePlayerAsync(Faker.Player());
        await StartQuestAsync(player, "qm_test_neighbor_gate");
        await PingAsync(player);

        await BefriendAsync(player, alice);
        await PingAsync(player);

        (await GetQuestAsync(player, "qm_test_neighbor_gate")).Progress.Should().Equal(1);
    }

    private Player CreatePlayerWithHouseAndSite()
    {
        var house = Faker.WorldObject(itemName: "test_quest_house", x: 0, y: 0, worldFlatId: 1);
        var site = Faker.WorldObject(itemName: "test_quest_house", x: 10, y: 10, worldFlatId: SiteId);
        site.SetAsConstructionSite("construction_3x3_2stage", 2);
        site.AddConstructionStage();
        site.AddConstructionStage();

        return Faker.Player(world: Faker.World(population: 100, objects: [house, site]));
    }

    private async Task<Player> SavePlayerAsync(Player player)
    {
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private async Task BefriendAsync(Player player, Player neighbor)
    {
        var players = await Context.Set<Player>()
            .Include(x => x.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .Where(x => x.Id == player.Id || x.Id == neighbor.Id)
            .ToListAsync(TestContext.Current.CancellationToken);

        players.Single(x => x.Id == player.Id).SendFriendRequest(players.Single(x => x.Id == neighbor.Id));

        foreach (var friend in players.SelectMany(x => x.Friends))
        {
            friend.Status = FriendshipStatus.Accepted;
        }

        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
    }

    private async Task<Quest> GetQuestAsync(Player player, string questName)
    {
        return await Context.Set<Player>()
            .AsNoTracking()
            .Where(x => x.Id == player.Id)
            .SelectMany(x => x.Quests)
            .SingleAsync(x => x.Name == questName, TestContext.Current.CancellationToken);
    }

    private async Task<ASObject> StartQuestAsync(Player player, string questName)
    {
        var response = await new RequestManualQuest(Context, NullLogger<RequestManualQuest>.Instance).HandlePacket([questName], player.Id, TestContext.Current.CancellationToken);
        EndRequest(response);

        return GetExtraData(response, questName);
    }

    // The client sends seenQuest when the player opens the quest dialog
    private async Task SeeQuestsAsync(Player player)
    {
        var request = new HandleQuestProgressRequest { ActionType = "seenQuest" };

        EndRequest(await new HandleQuestProgress(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken));
    }

    private async Task<ASObject> PingAsync(Player player)
    {
        var response = await new PingFeedQuests(Context).HandlePacket([], player.Id, TestContext.Current.CancellationToken);
        EndRequest(response);

        return response;
    }

    private async Task InitUserAsync(Player player)
    {
        EndRequest(await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken));
    }

    private async Task FinishAsync(Player player, int buildingId)
    {
        var request = new FinishRequest { Building = new BuildingFinishRequest { Id = buildingId } };

        EndRequest(await new Finish(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken));
    }

    private async Task SellAsync(Player player, int buildingId)
    {
        var request = new SellRequest { Building = new SellBuildingRequest { Id = buildingId } };

        EndRequest(await new Sell(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken));
    }

    private async Task OpenWorldAsync(Player player, WorldType worldType)
    {
        var request = new OpenWorldRequest { OwnerId = player.Snuid, WorldType = worldType };

        EndRequest(await new OpenWorld(Context, new ConfigurationBuilder().Build(), NullLogger<OpenWorld>.Instance).HandlePacket(request, player.Id, TestContext.Current.CancellationToken));
    }

    private async Task VisitAsync(Player player, Player neighbor)
    {
        var request = new InitialVisitRequest
        {
            Type = "neighborVisit",
            Content = new InitialVisitContent { RecipientId = neighbor.Snuid.ToString(), SenderId = player.Snuid.ToString() }
        };

        EndRequest(await new InitialVisit(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken));
    }

    private void EndRequest(ASObject response)
    {
        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
    }

    private static ASObject GetExtraData(ASObject response, string questName)
    {
        var metadata = (ASObject)response["metadata"];
        var quests = (List<object?>)metadata["QuestComponent"];

        return (ASObject)quests.Cast<ASObject>().Single(x => questName.Equals(x["name"]))["extraData"];
    }
}
