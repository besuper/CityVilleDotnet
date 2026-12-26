using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// test_spend_tower_1 needs 100 goods (40 cash), test_spend_tower_2 needs 1000 gold, test_spend_tower_3 needs 10 energy
[Collection("Database")]
public class PreUpgradeTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int TowerId = 5;

    [Theory]
    [InlineData("test_spend_tower_1", "goods", 60, 440, 5000, 100, 0)]
    [InlineData("test_spend_tower_2", "gold", 400, 500, 4600, 100, 0)]
    public async Task PreUpgrade_SpendResource_RemovesResourceAndSendsProgress(string itemName, string resource, int amount, int expectedGoods, int expectedGold, int expectedEnergy, int expectedXp)
    {
        var parameters = new ASObject { ["type"] = resource, ["amount"] = amount, ["operation"] = "spendResource" };

        await AssertSpendAsync(itemName, "SpendResource", parameters, resource, amount, expectedGoods, expectedGold, expectedEnergy, expectedXp);
    }

    [Fact]
    public async Task PreUpgrade_SpendEnergy_RemovesEnergyAndGivesXp()
    {
        var parameters = new ASObject { ["energy"] = 4, ["operation"] = "spendEnergy" };

        await AssertSpendAsync("test_spend_tower_3", "SpendEnergy", parameters, "energy", 4, expectedGoods: 500, expectedGold: 5000, expectedEnergy: 96, expectedXp: 4);
    }

    [Fact]
    public async Task PreUpgrade_MoreThanRemaining_ThrowsForceReload()
    {
        var player = await SeedPlayerAsync("test_spend_tower_1", spent: 60);

        var act = () => new PreUpgrade(Context).HandlePacket(new PreUpgradeRequest { ObjectId = TowerId, Params = new PreUpgradeParamsRequest { Amount = 41 } }, player.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.ForceReload);
        (await LoadPlayerAsync(player.Id)).Goods.Should().Be(500);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(0, null)]
    [InlineData(null, -5)]
    public void PreUpgrade_InvalidAmount_FailsValidation(int? energy, int? amount)
    {
        var request = new PreUpgradeRequest { ObjectId = TowerId, Params = new PreUpgradeParamsRequest { Energy = energy, Amount = amount } };

        new PreUpgradeRequestValidator().TestValidate(request).ShouldHaveValidationErrorFor(x => x.Params);
    }

    [Fact]
    public async Task BuyMechanicDataGate_PreUpgradeGate_ChargesRemainingRatioAndCompletesGate()
    {
        // floor(0.25 * 40) = 10
        var player = await SeedPlayerAsync("test_spend_tower_1", spent: 75);
        var request = new BuyMechanicDataGateRequest { Building = new BuyMechanicDataGateBuildingRequest { Id = TowerId }, Params = ["test_spend_tower_1", "spendRes"] };

        var response = await new BuyMechanicDataGate(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var stored = await LoadPlayerAsync(player.Id);

        stored.Cash.Should().Be(90);
        stored.GetWorld().Objects.Single().GetMechanicCounter("pre_upgrade").Should().Be(100);
    }

    [Theory]
    [InlineData(99, GameErrorType.ForceReload, "test_spend_tower_1", 99)]
    [InlineData(100, GameErrorType.NoError, "test_spend_tower_2", 0)]
    public async Task UpgradeBuilding_PreUpgradeGate_UpgradesAndResetsOnlyWhenComplete(int spent, GameErrorType expectedError, string expectedItemName, int expectedCounter)
    {
        var player = await SeedPlayerAsync("test_spend_tower_1", spent);

        var response = await new UpgradeBuilding(Context).HandlePacket(new UpgradeBuildingRequest { Building = new BuildingUpgradeBuildingRequest { Id = TowerId } }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be((int)expectedError);

        var tower = (await LoadPlayerAsync(player.Id)).GetWorld().Objects.Single();

        tower.ItemName.Should().Be(expectedItemName);
        tower.GetMechanicCounter("pre_upgrade").Should().Be(expectedCounter);
    }

    [Fact]
    public async Task Build_SpendEnergy_StillFillsBuildGate()
    {
        var player = await SeedPlayerAsync("test_spend_tower_1", spent: 0);
        var tower = player.GetWorld().Objects.Single();

        player.SpendOnMechanicGate(tower, GameSettingsManager.Instance.GetItem("test_spend_tower_1")!, "build", 3);

        player.Energy.Should().Be(97);
        tower.ToDto().MechanicData["build"].Should().BeEquivalentTo(new Dictionary<string, int> { ["energy"] = 3 });
    }

    private async Task AssertSpendAsync(string itemName, string gameMode, ASObject parameters, string resource, int amount, int expectedGoods, int expectedGold, int expectedEnergy, int expectedXp)
    {
        var player = await SeedPlayerAsync(itemName, spent: 0);

        // Raw packet: the client sends either "energy" or "amount", never both
        object[] packet = [TowerId, "pre_upgrade", gameMode, parameters];
        var response = await new PreUpgrade(Context).HandlePacket(packet, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var stored = await LoadPlayerAsync(player.Id);

        stored.Goods.Should().Be(expectedGoods);
        stored.Gold.Should().Be(expectedGold);
        stored.Energy.Should().Be(expectedEnergy);
        stored.Xp.Should().Be(player.Xp + expectedXp);
        stored.GetWorld().Objects.Single().ToDto().MechanicData["pre_upgrade"].Should().BeEquivalentTo(new Dictionary<string, int> { [resource] = amount });
    }

    private async Task<Player> SeedPlayerAsync(string itemName, int spent)
    {
        var tower = Faker.WorldObject(itemName: itemName, className: BuildingClassType.Residence, worldFlatId: TowerId);

        if (spent > 0)
        {
            tower.SetMechanicCounter("pre_upgrade", spent);
        }

        var player = Faker.Player(world: Faker.World(objects: [tower]));
        player.SetGoods(500);
        player.SetGold(5000);
        player.SetCash(100);
        player.SetEnergy(100);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private async Task<Player> LoadPlayerAsync(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>()
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);
    }
}
