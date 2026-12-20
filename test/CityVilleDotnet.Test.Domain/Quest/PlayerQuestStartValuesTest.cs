using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using PlayerEntity = CityVilleDotnet.Domain.Entities.Player;
using QuestEntity = CityVilleDotnet.Domain.Entities.Quest;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_castle, qm_test_book_chapter, qm_test_ghost_population, qm_test_night_light and qm_test_stock_levels in TestData/questSettings.xml
[Collection("Domain")]
public class PlayerQuestStartValuesTest
{
    private static QuestEntity StartQuest(PlayerEntity player, string questName)
    {
        player.StartQuest(QuestSettingsManager.Instance.GetItem(questName)!);

        return player.Quests.Single(x => x.Name == questName);
    }

    private static void AddHouse(Faker faker, PlayerEntity player)
    {
        player.GetWorld().AddBuilding(faker.WorldObject(itemName: "test_quest_house"));
        player.GetWorld().CalculatePopulation();
        player.HandleQuestsProgress("");
    }

    [Fact]
    public void Player_StartQuest_PopulationTask_IgnoresPopulationOwnedBeforeTheQuest()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World(population: 100, objects: [faker.WorldObject(itemName: "test_quest_house")]));

        var quest = StartQuest(player, "qm_test_castle");
        player.HandleQuestsProgress("");

        quest.GetExtraData("incrementalPopulation", "world_main").Should().Be(100);
        quest.Progress.Should().Equal(0, 0, 0, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_PopulationAddedThenRemoved_FollowsCurrentPopulation()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = StartQuest(player, "qm_test_castle");

        AddHouse(faker, player);
        AddHouse(faker, player);
        quest.Progress.Should().Equal(0, 0, 0, 200);

        player.GetWorld().RemoveBuilding(player.GetWorld().Objects.First());
        player.GetWorld().CalculatePopulation();
        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(0, 0, 0, 100);
    }

    [Fact]
    public void Player_HandleQuestsProgress_PopulationBelowStart_KeepsZero()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World(population: 100, objects: [faker.WorldObject(itemName: "test_quest_house")]));
        var quest = StartQuest(player, "qm_test_castle");

        player.GetWorld().RemoveBuilding(player.GetWorld().Objects.Single());
        player.GetWorld().CalculatePopulation();
        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(0, 0, 0, 0);
    }

    [Fact]
    public void Player_InitializeQuestStartValues_QuestStartedBeforeStartValues_KeepsProgress()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World(population: 400));
        var quest = faker.Quest(name: "qm_test_castle", length: 4);
        quest.Progress[3] = 150;
        player.Quests.Add(quest);

        player.InitializeQuestStartValues();
        player.HandleQuestsProgress("");

        quest.GetExtraData("incrementalPopulation", "world_main").Should().Be(250);
        quest.Progress.Should().Equal(0, 0, 0, 150);
    }

    [Fact]
    public void Player_InitializeQuestStartValues_CalledAgain_KeepsFirstStartValue()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = StartQuest(player, "qm_test_castle");
        AddHouse(faker, player);

        player.InitializeQuestStartValues();

        quest.GetExtraData("incrementalPopulation", "world_main").Should().Be(0);
        quest.ExtraData.Should().ContainSingle();
    }

    [Fact]
    public void Player_InitializeQuestStartValues_WorldSwitched_KeepsProgressOfSharedPopulationTasks()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.AddWorld(faker.World(population: 500, type: WorldType.Downtown));
        var quest = StartQuest(player, "qm_test_book_chapter");
        AddHouse(faker, player);
        quest.Progress.Should().Equal(100, 0, 0);

        player.SwitchWorld(WorldType.Downtown);
        player.InitializeQuestStartValues();
        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(100, 0, 0);
        quest.GetExtraData("incrementalPopulation", "world_downtown").Should().Be(400);
        quest.ExtraData.Should().ContainSingle();
    }

    [Fact]
    public void Player_HandleQuestsProgress_PopulationId_OnlyCountsThatPopulation()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World(objects: [faker.WorldObject(itemName: "test_multipop_house")]));
        var quest = StartQuest(player, "qm_test_ghost_population");

        player.GetWorld().AddBuilding(faker.WorldObject(itemName: "test_multipop_house"));
        player.GetWorld().AddBuilding(faker.WorldObject(itemName: "test_singlepop_house"));
        player.HandleQuestsProgress("");

        quest.GetExtraData("incrementalPopulation", "world_main").Should().Be(50);
        quest.Progress.Should().Equal(50);
    }

    [Fact]
    public void Player_AddItem_CityLights_OnlyCountsLightsEarnedSinceTheQuest()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.AddItem("test_city_light", 10);
        var quest = StartQuest(player, "qm_test_night_light");

        player.AddItem("test_city_light", 5);
        player.AddItem("test_city_light", 2);

        quest.GetExtraData("oldLightCount").Should().Be(10);
        quest.Progress.Should().Equal(0, 7);
    }

    [Fact]
    public void Player_AddXp_OnlyCountsLevelsGainedSinceTheQuest()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetLevel(2);
        var quest = StartQuest(player, "qm_test_gain_levels");

        player.AddXp(12);

        quest.GetExtraData("oldLevel").Should().Be(2);
        quest.Progress.Should().Equal(1);
    }

    [Fact]
    public void Player_HandleQuestsProgress_IncrementalExpansionCount_OnlyCountsExpansionsSinceTheQuest()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.IncrementExpansionsPurchased();
        player.IncrementExpansionsPurchased();
        var quest = StartQuest(player, "qm_test_city_birthday");

        player.IncrementExpansionsPurchased();
        player.HandleQuestsProgress("incrementalExpansionCount");

        quest.GetExtraData("incrementalExpansion").Should().Be(2);
        quest.Progress.Should().Equal(0, 0, 1);
    }

    [Fact]
    public void Player_CheckCompletedQuests_Sequel_StartsFromCurrentPopulation()
    {
        var faker = new Faker();
        var player = faker.Player(world: faker.World(population: 300));
        StartQuest(player, "qm_test_castle_intro");

        player.HandleQuestsProgress("seenQuest");
        player.CheckCompletedQuests();

        player.Quests.Single(x => x.Name == "qm_test_castle").GetExtraData("incrementalPopulation", "world_main").Should().Be(300);
    }
}
