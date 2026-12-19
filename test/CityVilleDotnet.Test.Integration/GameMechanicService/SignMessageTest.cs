using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

[Collection("Database")]
public class SignMessageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task SignMessage_ValidMessage_SavesOnSign()
    {
        var sign = Faker.WorldObject(itemName: "test_city_sign", className: BuildingClassType.Decoration, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [sign]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new SignMessage(Context);
        var request = CreateRequest(5, "RenameSign", "CITYVILLE");

        var response = await handler.HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var building = await Context.Set<WorldObject>().FirstAsync(x => x.Id == sign.Id, TestContext.Current.CancellationToken);
        building.SignMessage.Should().Be("CITYVILLE");
    }

    [Fact]
    public async Task SignMessage_ItemWithoutSignMechanic_ThrowsException()
    {
        var hotel = Faker.WorldObject(itemName: "test_named_hotel", className: BuildingClassType.Business, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [hotel]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new SignMessage(Context);
        var request = CreateRequest(5, "RenameSign", "CITYVILLE");

        var act = () => handler.HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();

        var building = await Context.Set<WorldObject>().FirstAsync(x => x.Id == hotel.Id, TestContext.Current.CancellationToken);
        building.SignMessage.Should().BeNull();
    }

    [Fact]
    public async Task SignMessage_WrongGameMode_ThrowsException()
    {
        var sign = Faker.WorldObject(itemName: "test_city_sign", className: BuildingClassType.Decoration, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [sign]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new SignMessage(Context);
        var request = CreateRequest(5, "GMPlay", "CITYVILLE");

        var act = () => handler.HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task SignMessage_InvalidUser_ThrowsException()
    {
        var handler = new SignMessage(Context);
        var request = CreateRequest(5, "RenameSign", "CITYVILLE");

        var act = () => handler.HandlePacket(request, Guid.NewGuid(), TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public void SignMessage_EmptyMessage_PassesValidation()
    {
        var validator = new SignMessageRequestValidator();

        var result = validator.TestValidate(CreateRequest(5, "RenameSign", string.Empty));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void SignMessage_MessageTooLong_FailsValidation()
    {
        var validator = new SignMessageRequestValidator();

        var result = validator.TestValidate(CreateRequest(5, "RenameSign", Faker.Random.String2(11)));

        result.ShouldHaveValidationErrorFor(x => x.Params.Name);
    }

    private static SignMessageRequest CreateRequest(int objectId, string gameMode, string name) => new()
    {
        ObjectId = objectId,
        GameMode = gameMode,
        Params = new SignMessageParamsRequest { Name = name }
    };
}
