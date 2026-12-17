using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CityVilleDotnet.Test.Integration.UserService;

// TestData: franchiseUnlockCost=20
[Collection("Database")]
public class AcquireFranchiseUnlockTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task AcquireFranchiseUnlock_BoughtTwice_RemovesCashAndIsSentBackOnLoad()
    {
        var player = await SeedPlayer(cash: 45);

        await new AcquireFranchiseUnlock(Context).HandlePacket(["test_lotsite"], player.Id, TestContext.Current.CancellationToken);
        var response = await new AcquireFranchiseUnlock(Context).HandlePacket(["test_lotsite"], player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        var stored = await LoadPlayer(player.Id);
        stored.Cash.Should().Be(5);
        stored.FranchiseUnlocksPurchased.Should().Be(2);

        var initResponse = await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var userInfo = (initResponse["data"] as ASObject)!["userInfo"] as ASObject;
        var playerData = userInfo!["player"] as ASObject;
        playerData!["franchiseUnlocksPurchased"].Should().Be(2);
    }

    [Fact]
    public async Task AcquireFranchiseUnlock_NotEnoughCash_ChangesNothing()
    {
        var player = await SeedPlayer(cash: 19);

        var act = () => new AcquireFranchiseUnlock(Context).HandlePacket(["test_lotsite"], player.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);

        var stored = await LoadPlayer(player.Id);
        stored.Cash.Should().Be(19);
        stored.FranchiseUnlocksPurchased.Should().Be(0);
    }

    private async Task<Player> SeedPlayer(int cash)
    {
        var player = Faker.Player();
        player.SetCash(cash);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private Task<Player> LoadPlayer(Guid playerId)
    {
        return Context.Set<Player>().AsNoTracking().FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);
    }
}
