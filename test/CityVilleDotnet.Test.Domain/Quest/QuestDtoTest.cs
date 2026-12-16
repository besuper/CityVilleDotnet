using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Test.Domain.Fixtures;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.Quest;

[Collection("Domain")]
public class QuestDtoTest
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Quest_ToDto_ActivatedTime_IsCreationTimeInSeconds()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var faker = new Faker();
        var quest = faker.Quest();

        quest.ToDto(faker.Player()).ActivatedTime.Should().Be(StartTime.ToUnixTimeSeconds());
    }

    [Fact]
    public void Quest_ToDto_StartedLessThanTenSecondsAgo_IsNew()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var faker = new Faker();
        var quest = faker.Quest();

        time.Advance(TimeSpan.FromSeconds(9));

        quest.ToDto(faker.Player()).IsNew.Should().BeTrue();
    }

    [Fact]
    public void Quest_ToDto_StartedMoreThanTenSecondsAgo_IsNotNew()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        var faker = new Faker();
        var quest = faker.Quest();

        time.Advance(TimeSpan.FromSeconds(11));

        quest.ToDto(faker.Player()).IsNew.Should().BeFalse();
    }

    [Fact]
    public void Quest_ToQuestComponent_OnlySendsActiveQuests()
    {
        var faker = new Faker();
        var active = faker.Quest(questType: QuestType.Active);
        var player = faker.Player();
        
        player.Quests.Clear();
        player.Quests.AddRange([active, faker.Quest(questType: QuestType.Completed), faker.Quest(questType: QuestType.Pending)]);

        var component = player.ToQuestComponent();

        component.Should().ContainSingle().Which.Name.Should().Be(active.Name);
    }

    [Theory]
    [InlineData("qm_test_alps_tracker", "gate", "pre_upgrade")]
    [InlineData("qm_test_broadway", "gate", "buildables,crew_build")]
    [InlineData("qm_test_themepark", "slots", "0,1,2")]
    [InlineData("qm_test_fishing", "groupId", "test_prey")]
    public void Quest_ToDto_ExtraData_ContainsTaskSetting(string questName, string key, string expected)
    {
        var faker = new Faker();

        var extraData = faker.Quest(name: questName, length: 1).ToDto(faker.Player()).ExtraData;

        extraData[key].Should().Be(expected);
    }

    [Fact]
    public void Quest_ToDto_ExtraData_WithoutStartValue_DoesNotContainIt()
    {
        var faker = new Faker();

        var extraData = faker.Quest(name: "qm_test_castle", length: 4).ToDto(faker.Player()).ExtraData;

        extraData.Should().BeEmpty();
    }

    [Fact]
    public void Quest_ToDto_ExtraData_NewNeighbors_OnlyContainsNeighborIds()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_gate", length: 1);
        player.Quests.Add(quest);
        player.UpdateNewNeighborQuests();

        var extraData = quest.ToDto(player).ExtraData;

        extraData["neighbors"].Should().BeOfType<List<string>>().Which.Should().BeEmpty();
        extraData["total"].Should().Be(2);
        extraData["max"].Should().Be(25);
    }
}
