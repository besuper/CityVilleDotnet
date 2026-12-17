using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.WorldObject;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.MechanicPack;

// See test_party*, test_gala_*, test_tower_*, test_govcenter_*, test_barn_* and <mechanicPacks> in TestData/gameSettings.xml
[Collection("Domain")]
public class MechanicPackTest
{
    [Fact]
    public void Player_RefreshMechanicPack_AfterValidatorDate_UsesValidatedPack()
    {
        var faker = new Faker();
        var party = faker.WorldObject(itemName: "test_party", className: BuildingClassType.Party);

        faker.Player().RefreshMechanicPack(party);

        party.MechanicPackName.Should().Be("test_party_biz");
        party.GetGameItem()!.GetSupplyStateMechanicClass().Should().Be("CustomerSupplyMechanic");
    }

    [Fact]
    public void Player_RefreshMechanicPack_BeforeValidatorDate_UsesPackWithoutValidator()
    {
        var faker = new Faker();
        var party = faker.WorldObject(itemName: "test_party_future", className: BuildingClassType.Party);

        faker.Player().RefreshMechanicPack(party);

        party.MechanicPackName.Should().Be("test_party_prebiz");
        party.GetGameItem()!.GetGameEventMechanic("upgrade")!.ClassName.Should().Be("UpgradeMechanic");
    }

    [Fact]
    public void Player_RefreshMechanicPack_LevelTooLow_UsesPackWithoutValidator()
    {
        var faker = new Faker();
        var party = faker.WorldObject(itemName: "test_party_level", className: BuildingClassType.Party);

        faker.Player().RefreshMechanicPack(party);

        party.MechanicPackName.Should().Be("test_party_prebiz");
    }

    [Fact]
    public void WorldObject_GetGameItem_WithoutMechanicPack_KeepsItemMechanics()
    {
        var party = new Faker().WorldObject(itemName: "test_party", className: BuildingClassType.Party);

        party.GetGameItem()!.Mechanics.Should().BeNull();
    }

    [Fact]
    public void Player_RefreshMechanicPack_LevelReached_UsesValidatedPack()
    {
        var faker = new Faker();
        var party = faker.WorldObject(itemName: "test_party_level", className: BuildingClassType.Party);
        var player = faker.Player();
        player.SetLevel(5);

        player.RefreshMechanicPack(party);

        party.MechanicPackName.Should().Be("test_party_biz");
    }

    [Theory]
    [InlineData(QuestType.Completed, "test_gala_biz")]
    [InlineData(QuestType.Expired, "test_gala_biz")]
    [InlineData(QuestType.Active, "test_gala_prebiz")]
    [InlineData(QuestType.Pending, "test_gala_prebiz")]
    public void Player_RefreshMechanicPack_GalaBeforeDate_DependsOnQuest(QuestType questType, string expectedPack)
    {
        var faker = new Faker();
        var gala = faker.WorldObject(itemName: "test_gala_1", className: BuildingClassType.Party);
        var player = faker.Player();
        player.Quests.Add(faker.Quest(name: "q_test_gala_3", length: 1, questType: questType));

        player.RefreshMechanicPack(gala);

        gala.MechanicPackName.Should().Be(expectedPack);
    }

    [Fact]
    public void Player_RefreshMechanicPack_GalaOtherQuestFinished_StaysClosed()
    {
        var faker = new Faker();
        var gala = faker.WorldObject(itemName: "test_gala_1", className: BuildingClassType.Party);
        var player = faker.Player();
        player.Quests.Add(faker.Quest(name: "qm_test_quest", questType: QuestType.Completed));
        player.Quests.Add(faker.Quest(name: "qm_test_quest_with_init", questType: QuestType.Expired));

        player.RefreshMechanicPack(gala);

        gala.MechanicPackName.Should().Be("test_gala_prebiz");
        gala.GetGameItem()!.GetSupplyStateMechanicClass().Should().BeNull();
    }

    [Fact]
    public void Player_RefreshMechanicPack_GalaAfterDate_OpensWithoutQuest()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(new DateTimeOffset(2099, 6, 17, 0, 0, 0, TimeSpan.Zero));
        var faker = new Faker();
        var gala = faker.WorldObject(itemName: "test_gala_1", className: BuildingClassType.Party);

        faker.Player().RefreshMechanicPack(gala);

        gala.MechanicPackName.Should().Be("test_gala_biz");
    }

    [Fact]
    public void Player_RefreshMechanicPack_TwoPlayers_DoNotShareTheirPack()
    {
        var faker = new Faker();
        var openGala = faker.WorldObject(itemName: "test_gala_1", className: BuildingClassType.Party);
        var closedGala = faker.WorldObject(itemName: "test_gala_1", className: BuildingClassType.Party);
        var player = faker.Player();
        player.Quests.Add(faker.Quest(name: "q_test_gala_3", length: 1, questType: QuestType.Completed));

        player.RefreshMechanicPack(openGala);
        faker.Player().RefreshMechanicPack(closedGala);

        openGala.GetGameItem()!.GetSupplyStateMechanicClass().Should().Be("CustomerSupplyMechanic");
        closedGala.GetGameItem()!.GetSupplyStateMechanicClass().Should().BeNull();
    }

    [Fact]
    public void Player_RefreshMechanicPack_ItemWithoutPacks_KeepsItsOwnMechanics()
    {
        var faker = new Faker();
        var gala = faker.WorldObject(itemName: "test_gala_max", className: BuildingClassType.Party);

        faker.Player().RefreshMechanicPack(gala);

        gala.MechanicPackName.Should().BeNull();
        gala.GetGameItem()!.GetSupplyStateMechanicClass().Should().Be("CustomerSupplyMechanic");
    }

    [Theory]
    [InlineData("test_tower_1", null, "test_tower_upgrade")]
    [InlineData("test_tower_1", 0, "test_tower_upgrade")]
    [InlineData("test_tower_1", 1, null)]
    [InlineData("test_tower_2", null, "test_tower_upgrade")]
    [InlineData("test_tower_3", null, null)]
    [InlineData("test_govcenter_1", null, "test_govcenter_upgrade")]
    [InlineData("test_govcenter_1", 1, "test_govcenter_neighborhood")]
    [InlineData("test_govcenter_2", null, "test_govcenter_neighborhood")]
    public void Player_RefreshMechanicPack_UpgradePack_DependsOnFlagAndLastLevel(string itemName, int? expiredFlag, string? expectedPack)
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: itemName);
        var player = faker.Player();

        if (expiredFlag is not null)
        {
            player.SetFlag("test_tower_expired", expiredFlag.Value);
            player.SetFlag("test_govcenter_expired", expiredFlag.Value);
        }

        player.RefreshMechanicPack(building);

        building.MechanicPackName.Should().Be(expectedPack);
    }

    // playerHasCoupon: a coupon bound to a building only counts for this building, and only with checkObjectId
    [Theory]
    [InlineData("test_tower_3", "test_tower_coupon", 7, "test_tower_wonder")]
    [InlineData("test_tower_3", "test_tower_coupon", null, "test_tower_wonder")]
    [InlineData("test_tower_3", "test_tower_coupon", 8, null)]
    [InlineData("test_tower_1", "test_tower_coupon", 7, "test_tower_upgrade")]
    [InlineData("test_govcenter_2", "test_govcenter_coupon", null, "test_govcenter_wonder")]
    [InlineData("test_govcenter_2", "test_govcenter_coupon", 7, "test_govcenter_neighborhood")]
    public void Player_RefreshMechanicPack_WonderPack_DependsOnCoupon(string itemName, string couponName, int? couponObjectId, string? expectedPack)
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: itemName, worldFlatId: 7);
        var player = faker.Player();
        player.GiveCoupon(couponName, couponObjectId);

        player.RefreshMechanicPack(building);

        building.MechanicPackName.Should().Be(expectedPack);
    }

    [Theory]
    [InlineData(14, null)]
    [InlineData(15, "test_simple_upgrade")]
    public void Player_RefreshMechanicPack_ValidatorNotOnItem_UsesGlobalValidator(int level, string? expectedPack)
    {
        var faker = new Faker();
        var barn = faker.WorldObject(itemName: "test_barn_1", className: BuildingClassType.Storage);
        var player = faker.Player();
        player.SetLevel(level);

        player.RefreshMechanicPack(barn);

        barn.MechanicPackName.Should().Be(expectedPack);
    }

    [Fact]
    public void WorldObject_GetGameItem_WithMechanicPack_KeepsOnlyNonRemovableMechanics()
    {
        var tower = new Faker().WorldObject(itemName: "test_tower_1", className: BuildingClassType.Skyscraper);
        tower.SetMechanicPack("test_tower_upgrade");

        var item = tower.GetGameItem()!;

        item.GetGameEventMechanic("upgrade")!.GateName.Should().Be("pre_upgrade");
        item.GetGameEventMechanic("harvestEndTS").Should().NotBeNull();
        item.GetGameEventMechanic("test_removable").Should().BeNull();

        var settingsItem = GameSettingsManager.Instance.GetItem("test_tower_1")!;
        settingsItem.GetGameEventMechanic("upgrade").Should().BeNull();
        settingsItem.GetGameEventMechanic("test_removable").Should().NotBeNull();
    }
}
