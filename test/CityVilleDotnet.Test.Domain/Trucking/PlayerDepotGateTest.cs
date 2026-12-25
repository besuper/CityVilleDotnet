using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.Trucking;

// test_dock pre_upgrade: 2 test_dock_part, 10 upgrade actions (20 cash), 500 premium goods (20 cash)
[Collection("Domain")]
public class PlayerDepotGateTest
{
    private static readonly GameItem DockItem = GameSettingsManager.Instance.GetItem("test_dock")!;
    private static readonly GatesItem ResourceGate = DockItem.GetGates().First(x => x.Name == "upgrade_resource");

    private static (CityVilleDotnet.Domain.Entities.Player Player, CityVilleDotnet.Domain.Entities.WorldObject Dock) CreatePlayerWithDock(int cash = 100, int premiumGoods = 0, int parts = 0, int upgradeActions = 0)
    {
        var faker = new Faker();
        var dock = faker.WorldObject(itemName: "test_dock", className: BuildingClassType.Storage);
        dock.SetUpgradeAction(upgradeActions);
        var player = faker.Player(world: faker.World(objects: [dock]));
        player.SetCash(cash);
        player.SetPremiumGoods(premiumGoods);

        if (parts > 0)
        {
            player.AddItem("test_dock_part", parts);
        }

        return (player, dock);
    }

    // ResourceGate::computeTotalCost: max(floor((1 - progress) * cashCost), 1), 0 when complete
    [Theory]
    [InlineData(0, 80)]
    [InlineData(250, 90)]
    [InlineData(499, 99)]
    [InlineData(500, 100)]
    [InlineData(9000, 100)]
    public void Player_BuyResourceGate_ChargesTheMissingRatioAndKeepsResources(int premiumGoods, int expectedCash)
    {
        var (player, dock) = CreatePlayerWithDock(premiumGoods: premiumGoods);

        player.BuyResourceGate(dock, ResourceGate);

        player.Cash.Should().Be(expectedCash);
        player.PremiumGoods.Should().Be(premiumGoods);
        dock.BoughtGateName.Should().Be("upgrade_resource");
    }

    [Fact]
    public void Player_BuyResourceGate_AlreadyBought_ChargesOnce()
    {
        var (player, dock) = CreatePlayerWithDock();

        player.BuyResourceGate(dock, ResourceGate);
        player.BuyResourceGate(dock, ResourceGate);

        player.Cash.Should().Be(80);
    }

    [Fact]
    public void Player_BuyResourceGate_NotEnoughCash_ThrowsAndKeepsGateLocked()
    {
        var (player, dock) = CreatePlayerWithDock(cash: 19);

        var act = () => player.BuyResourceGate(dock, ResourceGate);

        act.Should().Throw<DomainException>();
        dock.BoughtGateName.Should().BeNull();
    }

    [Theory]
    [InlineData(2, 10, 500, true)]
    [InlineData(1, 10, 500, false)]
    [InlineData(2, 9, 500, false)]
    [InlineData(2, 10, 499, false)]
    public void Player_HasGateKeys_Composite_RequiresEveryGate(int parts, int upgradeActions, int premiumGoods, bool expected)
    {
        var (player, dock) = CreatePlayerWithDock(premiumGoods: premiumGoods, parts: parts, upgradeActions: upgradeActions);

        player.HasGateKeys(dock, DockItem, "pre_upgrade").Should().Be(expected);
    }

    [Fact]
    public void Player_HasGateKeys_BoughtResourceGate_IsUnlockedWithoutResources()
    {
        var (player, dock) = CreatePlayerWithDock(parts: 2, upgradeActions: 10);
        player.BuyResourceGate(dock, ResourceGate);

        player.HasGateKeys(dock, DockItem, "pre_upgrade").Should().BeTrue();
    }

    [Fact]
    public void Player_HasGateKeys_UnknownGate_Throws()
    {
        var (player, dock) = CreatePlayerWithDock();

        var act = () => player.HasGateKeys(dock, DockItem, "unknown");

        act.Should().Throw<Exception>().WithMessage("Can't find gate unknown*");
    }

    [Fact]
    public void WorldObject_ToDto_BoughtGate_SendsGateDataUntilUpgrade()
    {
        var (player, dock) = CreatePlayerWithDock();
        dock.ToDto().MechanicData.Should().NotContainKey("gateData");

        player.BuyResourceGate(dock, ResourceGate);

        var gateData = dock.ToDto().MechanicData["gateData"].Should().BeOfType<Dictionary<string, GateDataDto>>().Subject;
        gateData["upgrade_resource"].CashBought.Should().BeTrue();

        dock.UpgradeBuilding(DockItem, "test_dock_2");

        dock.ToDto().MechanicData.Should().NotContainKey("gateData");
    }
}
