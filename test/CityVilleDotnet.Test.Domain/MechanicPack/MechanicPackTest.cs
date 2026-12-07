using AwesomeAssertions;
using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Test.Domain.MechanicPack;

// See test_party* and the test_party_biz / test_party_prebiz packs in TestData/gameSettings.xml
[Collection("Domain")]
public class MechanicPackTest
{
    [Fact]
    public void GameItem_GetDateMechanicPackName_AfterValidatorDate_ReturnsValidatedPack()
    {
        var item = GameSettingsManager.Instance.GetItem("test_party")!;

        item.GetDateMechanicPackName(DateTimeOffset.UtcNow).Should().Be("test_party_biz");
    }

    [Fact]
    public void GameItem_GetDateMechanicPackName_BeforeValidatorDate_ReturnsPackWithoutValidator()
    {
        var item = GameSettingsManager.Instance.GetItem("test_party")!;

        item.GetDateMechanicPackName(new DateTimeOffset(2019, 12, 31, 0, 0, 0, TimeSpan.Zero)).Should().Be("test_party_prebiz");
    }

    [Fact]
    public void GameItem_GetDateMechanicPackName_NotDateValidator_ReturnsNull()
    {
        var item = GameSettingsManager.Instance.GetItem("test_party_level")!;

        item.GetDateMechanicPackName(DateTimeOffset.UtcNow).Should().BeNull();
    }

    [Fact]
    public void GameSettingsManager_Initialize_AvailablePack_ReplacesItemMechanics()
    {
        GameSettingsManager.Instance.GetItem("test_party")!.GetSupplyStateMechanicClass().Should().Be("CustomerSupplyMechanic");
        GameSettingsManager.Instance.GetItem("test_party_future")!.GetGameEventMechanic("upgrade")!.ClassName.Should().Be("UpgradeMechanic");
    }

    [Fact]
    public void GameSettingsManager_Initialize_NotDateValidator_KeepsItemMechanics()
    {
        GameSettingsManager.Instance.GetItem("test_party_level")!.Mechanics.Should().BeNull();
    }
}
