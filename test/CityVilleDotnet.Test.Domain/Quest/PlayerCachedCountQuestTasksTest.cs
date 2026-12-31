using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Franchise;
using CityVilleDotnet.Factory.FranchiseLocation;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_cached_counts in TestData/questSettings.xml
[Collection("Domain")]
public class PlayerCachedCountQuestTasksTest
{
    private const string QuestName = "qm_test_cached_counts";

    private static CityVilleDotnet.Domain.Entities.Player CreatePlayerWithSomethingToCount(Faker faker)
    {
        var constructionSite = faker.WorldObject(itemName: "test_completed_a");
        constructionSite.SetAsConstructionSite("test_completed_site", 0);

        var enclosure = faker.WorldObject(itemName: "test_count_enclosure", className: BuildingClassType.ZooEnclosure);
        enclosure.AddToStorage("test_kw_item", 4);

        var world = faker.World(objects:
        [
            faker.WorldObject(itemName: "test_completed_a"),
            constructionSite,
            faker.WorldObject(itemName: "test_spend_tower_1"),
            faker.WorldObject(itemName: "test_spend_tower_2"),
            faker.WorldObject(itemName: "test_spend_tower_3"),
            faker.WorldObject(itemName: "test_storage_hood", className: BuildingClassType.Neighborhood),
            faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business),
            faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business),
            faker.WorldObject(itemName: "test_count_headquarter", className: BuildingClassType.Headquarter),
            enclosure
        ]);

        var openLocations = new[] { faker.FranchiseLocation(), faker.FranchiseLocation(), faker.FranchiseLocation() };
        foreach (var location in openLocations)
        {
            location.TimeLastOperated = 1;
        }

        var player = faker.Player(world: world);
        player.AddItemToCollection("testcollection", "testitem1", 4);
        player.AddItem("test_family_house", 3, "residence");
        player.AddItem("test_family_house");
        player.Franchises.Add(faker.Franchise(locations: [.. openLocations, faker.FranchiseLocation()]));

        return player;
    }

    [Fact]
    public void Player_HandleQuestsProgress_CachedCounts_CountsEachTask()
    {
        var faker = new Faker();
        var player = CreatePlayerWithSomethingToCount(faker);
        var quest = faker.Quest(name: QuestName, length: 10);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(2, 3, 2, 4, 3, 1, 4, 3, 2, 1);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CachedCounts_SameTasksInTwoQuests_GiveSameProgress()
    {
        var faker = new Faker();
        var player = CreatePlayerWithSomethingToCount(faker);
        var firstQuest = faker.Quest(name: QuestName, length: 10);
        var secondQuest = faker.Quest(name: QuestName, length: 10);
        player.Quests.Add(firstQuest);
        player.Quests.Add(secondQuest);

        player.HandleQuestsProgress("");

        secondQuest.Progress.Should().Equal(firstQuest.Progress);
    }

    // The last four tasks never go down: enclosure animals, franchises, buildings by class and headquarters
    [Fact]
    public void Player_HandleQuestsProgress_CachedCounts_NothingLeftToCount_OnlyLastFourTasksKeepProgress()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World(objects: [faker.WorldObject(itemName: "test_kw_other")]));
        var quest = faker.Quest(name: QuestName, length: 10);
        Array.Fill(quest.Progress, 4);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(0, 0, 0, 0, 0, 0, 4, 4, 4, 4);
    }
}
