using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

// See test_gondola_track in TestData/gameSettings.xml
[Collection("Domain")]
public class WorldObjectTrackStateTest
{
    [Theory]
    [InlineData(BuildingClassType.GondolaTrack)]
    [InlineData(BuildingClassType.MonorailTrack)]
    public void WorldObject_UpdateTrackState_Track_SetsState(BuildingClassType className)
    {
        var faker = new Faker();
        var track = faker.WorldObject(className: className);

        track.UpdateTrackState(WorldObjectState.StraightSeNw);

        track.State.Should().Be(WorldObjectState.StraightSeNw);
    }

    [Fact]
    public void WorldObject_UpdateTrackState_NotATrack_ThrowsException()
    {
        var faker = new Faker();
        var station = faker.WorldObject(className: BuildingClassType.GondolaStation);

        var act = () => station.UpdateTrackState(WorldObjectState.StraightSeNw);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidState);
        station.State.Should().Be(WorldObjectState.Static);
    }

    [Fact]
    public void WorldObject_UpdateTrackState_NotATrackState_ThrowsException()
    {
        var faker = new Faker();
        var track = faker.WorldObject(className: BuildingClassType.GondolaTrack);

        var act = () => track.UpdateTrackState(WorldObjectState.Open);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidState);
        track.State.Should().Be(WorldObjectState.Static);
    }

    [Fact]
    public void GameItem_GetBuildingClassType_GondolaTrackType_ReturnsGondolaTrack()
    {
        var item = GameSettingsManager.Instance.GetItem("test_gondola_track");

        item!.GetBuildingClassType().Should().Be(BuildingClassType.GondolaTrack);
    }

    [Fact]
    public void World_CountBuildingByClassName_Decoration_CountsGondolaTrack()
    {
        var faker = new Faker();
        var track = faker.WorldObject(className: BuildingClassType.GondolaTrack);
        var world = faker.World(objects: [track]);

        world.CountBuildingByClassName("Decoration").Should().Be(1);
    }
}
