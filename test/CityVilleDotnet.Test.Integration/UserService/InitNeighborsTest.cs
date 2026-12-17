using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class InitNeighborsTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task InitNeighbors_NeighborMax_CountsAcceptedFriendsWithoutSamantha()
    {
        var samantha = await SeedSamantha();
        var player = Faker.Player();

        AddFriend(player, samantha, FriendshipStatus.Accepted);
        AddFriend(player, Faker.Player(), FriendshipStatus.Accepted);
        AddFriend(player, Faker.Player(), FriendshipStatus.Accepted);
        AddFriend(player, Faker.Player(), FriendshipStatus.Pending);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new InitNeighbors(Context).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        var data = response["data"] as ASObject;
        data!["neighborMax"].Should().Be(2);
    }

    [Fact]
    public async Task InitNeighbors_NoFriend_SendsZeroNeighborMax()
    {
        var player = Faker.Player();

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new InitNeighbors(Context).HandlePacket([], player.Id, TestContext.Current.CancellationToken);

        var data = response["data"] as ASObject;
        data!["neighborMax"].Should().Be(0);
    }

    private static void AddFriend(Player player, Player friend, FriendshipStatus status)
    {
        player.SendFriendRequest(friend);
        player.Friends.Single(x => x.GetFriend() == friend).Status = status;
    }

    // Snuid is an identity column, Samantha's -1 has to be forced like in SamanthaSeeder
    private async Task<Player> SeedSamantha()
    {
        var samantha = Faker.Player();
        samantha.Snuid = -1;

        await Context.AddAsync(samantha, TestContext.Current.CancellationToken);
        await Context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [Player] ON", TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        await Context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [Player] OFF", TestContext.Current.CancellationToken);

        return samantha;
    }
}
