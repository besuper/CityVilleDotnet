using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;
using EarlyUnlockHandler = CityVilleDotnet.Api.Services.UserService.EarlyUnlock;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class EarlyUnlockTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task EarlyUnlock_ValidFeature_SavesUnlockCashAndBonusItem()
    {
        var user = Faker.Player();
        user.SetCash(20);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new EarlyUnlockHandler(Context);

        var response = await handler.HandlePacket(new EarlyUnlockRequest { Name = "test_early_unlock" }, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>()
            .Include(x => x.EarlyUnlocks)
            .Include(x => x.InventoryItems)
            .FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);

        player.Cash.Should().Be(5);
        player.CountInventoryItem("test_res_base").Should().Be(1);
        player.EarlyUnlocks.Should().ContainSingle(x => x.Name == "test_early_unlock");
    }

    [Fact]
    public void EarlyUnlock_EmptyName_FailsValidation()
    {
        var validator = new EarlyUnlockRequestValidator();

        var result = validator.TestValidate(new EarlyUnlockRequest { Name = string.Empty });

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void EarlyUnlock_NameTooLong_FailsValidation()
    {
        var validator = new EarlyUnlockRequestValidator();

        var result = validator.TestValidate(new EarlyUnlockRequest { Name = Faker.Random.String2(65) });

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }
}
