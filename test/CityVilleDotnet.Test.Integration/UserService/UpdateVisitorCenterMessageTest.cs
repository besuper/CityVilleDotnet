using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class UpdateVisitorCenterMessageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task UpdateVisitorCenterMessage_ValidMessage_SavesOnPlayedWorld()
    {
        var user = Faker.Player();
        var message = Faker.Random.String2(150);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new UpdateVisitorCenterMessage(Context);

        var response = await handler.HandlePacket(new UpdateVisitorCenterMessageRequest { Message = message }, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>()
            .Include(x => x.Worlds)
            .FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);

        player.GetWorldByType(WorldType.Main)!.VisitorCenterMessage.Should().Be(message);
    }

    [Fact]
    public void UpdateVisitorCenterMessage_EmptyMessage_PassesValidation()
    {
        var validator = new UpdateVisitorCenterMessageRequestValidator();

        var result = validator.TestValidate(new UpdateVisitorCenterMessageRequest { Message = string.Empty });

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateVisitorCenterMessage_MessageTooLong_FailsValidation()
    {
        var validator = new UpdateVisitorCenterMessageRequestValidator();

        var result = validator.TestValidate(new UpdateVisitorCenterMessageRequest { Message = Faker.Random.String2(151) });

        result.ShouldHaveValidationErrorFor(x => x.Message);
    }
}
