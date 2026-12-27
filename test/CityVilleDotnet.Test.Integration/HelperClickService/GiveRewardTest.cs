using AwesomeAssertions;
using CityVilleDotnet.Api.Services.HelperClickService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HelperClick;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.HelperClickService;

// See NPC_reward_parachute in TestData/gameSettings.xml
[Collection("Database")]
public class GiveRewardTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task GiveReward_SentClicks_PaysPerFriendAndDeletesOnlySentClicks()
    {
        var player = Faker.Player();
        player.HelperClicks.AddRange([Faker.HelperClick(friendSnuid: 1), Faker.HelperClick(friendSnuid: 1), Faker.HelperClick(friendSnuid: 2)]);
        player.MarkHelperClicksSent();
        player.HelperClicks.Add(Faker.HelperClick(friendSnuid: 3));
        var xp = player.Xp;

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new GiveReward(Context).HandlePacket(new GiveRewardRequest { Type = HelperClickType.VacationDestination }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await Context.Set<Player>().AsNoTracking()
            .Include(x => x.HelperClicks)
            .FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Xp.Should().Be(xp + 2);
        storedPlayer.HelperClicks.Should().ContainSingle().Which.FriendSnuid.Should().Be(3);
    }
}
