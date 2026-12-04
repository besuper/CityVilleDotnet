using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_player_state and qm_test_unique_objects in TestData/questSettings.xml
// The world needs at least one object for the global quest checks to run (Player.IsWorldLoaded)
[Collection("Domain")]
public class PlayerStateQuestTasksTest
{
    private static Player CreatePlayer(Faker faker, params string[] objectNames)
    {
        var objects = objectNames.DefaultIfEmpty("test_filler").Select(name => faker.WorldObject(itemName: name)).ToList();

        return faker.Player(world: faker.World(objects: objects));
    }

    [Fact]
    public void Player_HandleQuestsProgress_CountTicketObjectsByType_SetsTicketCount()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_player_state", length: 3);
        player.Quests.Add(quest);
        player.AddItem("test_ticket_add");
        player.AddItem("test_ticket_add");

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(6, 0, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_GetFlag_SetsFlagValue()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_player_state", length: 3);
        player.Quests.Add(quest);
        player.SetFlag("test_quest_flag", 2);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(0, 2, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_TicketsAndFlagsNotLoaded_KeepsHighestProgress()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_player_state", length: 3);
        quest.Progress[0] = 4;
        quest.Progress[1] = 3;
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(4, 3, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_TestSeenFlag_SeenFlag_CompletesTask()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_player_state", length: 3);
        player.Quests.Add(quest);
        player.SetSeenFlag("test_quest_seen");

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(0, 0, 1);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CountUniqueWorldObjectsByName_FirstGroupOwned_CompletesTask()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker, "test_unique_a");
        var quest = faker.Quest(name: "qm_test_unique_objects", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(3);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CountUniqueWorldObjectsByName_OtherGroupsOwned_CountsEachGroupOnce()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker, "test_unique_b", "test_unique_b2", "test_unique_c");
        var quest = faker.Quest(name: "qm_test_unique_objects", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(2);
    }
}
