using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using FluorineFx;
using Microsoft.AspNetCore.Http;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class GetAvatarDataTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string BaseUrl = "https://cityville.test/base";

    private async Task<Player> SeedPlayer(string? profilePictureUrl = null)
    {
        var player = Faker.Player();
        player.ProfilePictureUrl = profilePictureUrl;

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return player;
    }

    private GetAvatarData CreateHandler()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("cityville.test");
        httpContext.Request.PathBase = "/base";

        return new GetAvatarData(Context, new HttpContextAccessor { HttpContext = httpContext });
    }

    [Fact]
    public async Task GetAvatarData_NonFriend_ReturnsNameAndPicture()
    {
        var player = await SeedPlayer();
        var other = await SeedPlayer("/pictures/test.png?version=1");

        var response = await CreateHandler().HandlePacket(new GetAvatarDataRequest { UserIds = [other.Snuid] }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        var avatar = response["data"].Should().BeOfType<List<ASObject>>().Subject.Should().ContainSingle().Subject;
        avatar["uid"].Should().Be(other.Snuid.ToString());
        avatar["firstName"].Should().Be(other.Username);
        avatar["name"].Should().Be(other.Username);
        avatar["picture"].Should().Be($"{BaseUrl}/pictures/test.png?version=1");
    }

    [Fact]
    public async Task GetAvatarData_NoProfilePicture_ReturnsBlankPicture()
    {
        var player = await SeedPlayer();

        var response = await CreateHandler().HandlePacket(new GetAvatarDataRequest { UserIds = [player.Snuid] }, player.Id, TestContext.Current.CancellationToken);

        var avatar = response["data"].Should().BeOfType<List<ASObject>>().Subject.Should().ContainSingle().Subject;
        avatar["picture"].Should().Be($"{BaseUrl}/blank.png");
    }

    [Fact]
    public async Task GetAvatarData_ClientStringIds_ReturnsOnlyRequestedPlayers()
    {
        var player = await SeedPlayer();
        var first = await SeedPlayer();
        var second = await SeedPlayer();
        object[] clientParams = [new object[] { first.Snuid.ToString(), second.Snuid.ToString() }];

        var response = await CreateHandler().HandlePacket(clientParams, player.Id, TestContext.Current.CancellationToken);

        var avatars = response["data"].Should().BeOfType<List<ASObject>>().Subject;
        avatars.Select(x => x["uid"]).Should().BeEquivalentTo(new object[] { first.Snuid.ToString(), second.Snuid.ToString() });
    }

    [Fact]
    public async Task GetAvatarData_UnknownId_ReturnsEmptyList()
    {
        var player = await SeedPlayer();

        var response = await CreateHandler().HandlePacket(new GetAvatarDataRequest { UserIds = [int.MaxValue] }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        response["data"].Should().BeOfType<List<ASObject>>().Subject.Should().BeEmpty();
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void GetAvatarDataRequestValidator_IdCount_IsLimited(int count, bool isValid)
    {
        var result = new GetAvatarDataRequestValidator().TestValidate(new GetAvatarDataRequest { UserIds = new int[count] });

        result.IsValid.Should().Be(isValid);
    }
}
