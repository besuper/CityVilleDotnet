using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.WorldObject;
using WorldObjectEntity = CityVilleDotnet.Domain.Entities.WorldObject;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_stored_harvest in TestData/questSettings.xml
// Tasks: test_family_house by name, Residence by class, test_family by keyword, ^test_family_ by regex, test_harvest_hood by name
[Collection("Domain")]
public class PlayerStoredObjectsQuestTasksTest
{
    private static List<WorldObjectEntity> StoredObjects(Faker faker)
    {
        return
        [
            faker.WorldObject(itemName: "test_family_house", className: BuildingClassType.Residence),
            faker.WorldObject(itemName: "test_family_house", className: BuildingClassType.Residence),
            faker.WorldObject(itemName: "test_harvest_house", className: BuildingClassType.Residence)
        ];
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestResidenceByName_CountsMatchingStoredObjectsWhenContainerDoesNotMatch()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_stored_harvest", length: 5);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestResidenceByName", itemName: "test_harvest_hood", storedObjects: StoredObjects(faker));

        quest.Progress.Should().Equal(2, 0, 0, 0, 1);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestByClass_CountsStoredObjectsOfTheClass()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_stored_harvest", length: 5);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestByClass", className: BuildingClassType.Neighborhood.ToString(), storedObjects: StoredObjects(faker));

        quest.Progress.Should().Equal(0, 3, 0, 0, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestByKeyword_CountsStoredObjectsWithTheKeyword()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_stored_harvest", length: 5);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestByKeyword", itemName: "test_harvest_hood", storedObjects: StoredObjects(faker));

        quest.Progress.Should().Equal(0, 0, 2, 0, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestResidenceByRegEx_CountsStoredObjectsMatchingTheRegEx()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_stored_harvest", length: 5);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestResidenceByRegEx", itemName: "test_harvest_hood", storedObjects: StoredObjects(faker));

        quest.Progress.Should().Equal(0, 0, 0, 2, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestResidenceByName_WithoutStoredObjects_CountsOnlyTheContainer()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_stored_harvest", length: 5);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestResidenceByName", itemName: "test_harvest_hood");

        quest.Progress.Should().Equal(0, 0, 0, 0, 1);
    }
}
