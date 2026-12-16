using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using Microsoft.Extensions.Time.Testing;
using PlayerEntity = CityVilleDotnet.Domain.Entities.Player;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_rafting, qm_test_neighbor_gate and qm_test_neighbor_gate_low_max in TestData/questSettings.xml
[Collection("Domain")]
public class PlayerNeighborCountTasksTest
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static void AddNeighbor(Faker faker, PlayerEntity player, int snuid, FriendshipStatus status = FriendshipStatus.Accepted)
    {
        var neighbor = faker.Player();
        neighbor.Snuid = snuid;
        player.SendFriendRequest(neighbor);
        player.Friends.Single(x => x.GetFriend() == neighbor).Status = status;
    }

    [Theory]
    [InlineData(43199, 1)]
    [InlineData(43200, 2)]
    public void Player_UpdateNeighborVisit_SameNeighbor_CountsAgainAfterTwelveHours(int secondsBetweenVisits, int expected)
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_rafting", length: 4);
        player.Quests.Add(quest);

        player.UpdateNeighborVisit(10);
        time.Advance(TimeSpan.FromSeconds(secondsBetweenVisits));
        player.UpdateNeighborVisit(10);

        quest.Progress.Should().Equal(0, 0, expected, 0);
    }

    [Fact]
    public void Player_UpdateNeighborVisit_TotalReached_StopsCounting()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_rafting", length: 4);
        player.Quests.Add(quest);

        for (var snuid = 1; snuid <= 5; snuid++)
        {
            player.UpdateNeighborVisit(snuid);
        }

        quest.Progress.Should().Equal(0, 0, 3, 0);
        quest.GetExtraDataSubKeys("neighborsVisited").Should().Equal("1", "2", "3");
    }

    [Fact]
    public void Player_UpdateNewNeighborQuests_OnlyCountsNeighborsAddedSinceTheQuest()
    {
        var faker = new Faker();
        var player = faker.Player();
        AddNeighbor(faker, player, 10);
        var quest = faker.Quest(name: "qm_test_neighbor_gate", length: 1);
        player.Quests.Add(quest);

        player.UpdateNewNeighborQuests();
        quest.Progress.Should().Equal(0);

        AddNeighbor(faker, player, 11);
        player.UpdateNewNeighborQuests();
        quest.Progress.Should().Equal(1);
    }

    [Fact]
    public void Player_UpdateNewNeighborQuests_NoNeighborAtStart_CountsTheFirstOne()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_gate", length: 1);
        player.Quests.Add(quest);
        player.UpdateNewNeighborQuests();

        AddNeighbor(faker, player, 10);
        player.UpdateNewNeighborQuests();

        quest.Progress.Should().Equal(1);
    }

    [Fact]
    public void Player_UpdateNewNeighborQuests_SamanthaAndPendingRequest_AreNotCounted()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_gate", length: 1);
        player.Quests.Add(quest);
        player.UpdateNewNeighborQuests();

        AddNeighbor(faker, player, -1);
        AddNeighbor(faker, player, 10, FriendshipStatus.Pending);
        player.UpdateNewNeighborQuests();

        quest.Progress.Should().Equal(0);
    }

    // max is 3 and total 2: with 2 neighbors only 1 is still required, with 3 none
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    public void Player_UpdateNewNeighborQuests_CloseToMax_RequiresFewerNeighbors(int neighbors, int expected)
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_gate_low_max", length: 1);
        player.Quests.Add(quest);

        for (var snuid = 1; snuid <= neighbors; snuid++)
        {
            AddNeighbor(faker, player, snuid);
        }

        player.UpdateNewNeighborQuests();

        quest.Progress.Should().Equal(expected);
    }
}
