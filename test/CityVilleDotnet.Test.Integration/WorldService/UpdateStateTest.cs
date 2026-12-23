using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

// See test_gondola_track in TestData/gameSettings.xml
[Collection("Database")]
public class UpdateStateTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task UpdateState_GondolaTracks_SavesStates()
    {
        var trackByTempId = Faker.WorldObject(itemName: "test_gondola_track", className: BuildingClassType.GondolaTrack, tempId: 16777231, worldFlatId: 1);
        var trackByFlatId = Faker.WorldObject(itemName: "test_gondola_track", className: BuildingClassType.GondolaTrack, worldFlatId: 2);
        var untouchedTrack = Faker.WorldObject(itemName: "test_gondola_track", className: BuildingClassType.GondolaTrack, worldFlatId: 3);
        var player = Faker.Player(world: Faker.World(objects: [trackByTempId, trackByFlatId, untouchedTrack]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new UpdateStateRequest
        {
            Params = [new Dictionary<string, object> { ["16777231"] = "straight_SE_NW", ["2"] = "curved_NW_NE" }]
        };

        var response = await new UpdateState(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        (await LoadState(trackByTempId)).Should().Be(WorldObjectState.StraightSeNw);
        (await LoadState(trackByFlatId)).Should().Be(WorldObjectState.CurvedNwNe);
        (await LoadState(untouchedTrack)).Should().Be(WorldObjectState.Static);
    }

    private Task<WorldObjectState> LoadState(WorldObject track)
    {
        return Context.Set<WorldObject>().Where(x => x.Id == track.Id).Select(x => x.State).SingleAsync(TestContext.Current.CancellationToken);
    }
}
