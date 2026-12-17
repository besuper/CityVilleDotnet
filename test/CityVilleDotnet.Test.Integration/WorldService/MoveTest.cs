using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class MoveTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task Move_ValidRequest_UpdatesBuildingPosition()
    {
        var building = Faker.WorldObject(x: 10, y: 20, direction: 0);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Move(Context);
        var request = new MoveRequest
        {
            Building = new MoveBuildingRequest
            {
                Position = new PerformActionPositionRequest { X = 30, Y = 40, Z = 0 },
                Direction = 2,
                Id = building.WorldFlatId
            }
        };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedObj = await Context.Set<WorldObject>().FirstAsync(x => x.Id == building.Id, TestContext.Current.CancellationToken);
        updatedObj.X.Should().Be(30);
        updatedObj.Y.Should().Be(40);
        updatedObj.Direction.Should().Be(2);
    }

    [Fact]
    public async Task Move_MacroObjectCandidate_DetachesFromMacroObject()
    {
        var terminal = Faker.WorldObject(itemName: "test_airport_terminal", className: BuildingClassType.MechanicMapResource, x: 10, y: 10, worldFlatId: 1);
        var extension = Faker.WorldObject(itemName: "test_airport_extension", className: BuildingClassType.MechanicMapResource, x: 13, y: 10, worldFlatId: 2);
        var world = Faker.World(objects: [terminal, extension]);
        world.CreateMacroObject("test_airport_macro", "test_airport_terminal", [terminal]);
        world.PlaceMacroObjectCandidate(extension, "terminalVerification");
        extension.IsMacroObjectCandidate.Should().BeTrue();
        var player = Faker.Player(world: world);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new MoveRequest
        {
            Building = new MoveBuildingRequest
            {
                Position = new PerformActionPositionRequest { X = 30, Y = 30, Z = 0 },
                Direction = 0,
                Id = 2
            }
        };

        var response = await new Move(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var movedExtension = await Context.Set<WorldObject>().FirstAsync(x => x.Id == extension.Id, TestContext.Current.CancellationToken);
        movedExtension.ParentMacroObjectId.Should().BeNull();
        movedExtension.IsMacroObjectCandidate.Should().BeFalse();
    }

    [Fact]
    public async Task Move_BuildingNotFound_ThrowsForceReload()
    {
        var building = Faker.WorldObject(x: 10, y: 20, direction: 0);
        var world = Faker.World(objects: [building]);
        var user = Faker.Player(world: world);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new Move(Context);
        var request = new MoveRequest
        {
            Building = new MoveBuildingRequest
            {
                Position = new PerformActionPositionRequest { X = 30, Y = 40, Z = 0 },
                Direction = 0,
                Id = 0
            }
        };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.ForceReload);
    }
}