using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.ViewComponents;

public class SocialNotificationsViewComponent(CityVilleDbContext dbContext) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(bool friendRequests)
    {
        if (UserClaimsPrincipal.GetPlayerId() is not { } playerId)
        {
            return View(0);
        }

        if (friendRequests)
        {
            return View(await dbContext.Set<Friend>().CountAsync(x => x.Player!.Id == playerId && x.Status == FriendshipStatus.Pending && x.Requested));
        }

        var now = ServerUtils.TimeProvider.GetUtcNow().UtcDateTime;

        var notifications = await dbContext.Set<Player>()
            .Where(x => x.Id == playerId)
            .Select(x => x.SocialPosts.SelectMany(p => p.Helpers).Count(h => h.HelpedAt > x.SocialNotificationsSeenAt)
                         + dbContext.Set<SocialPost>().Count(p => p.Type != SocialPostType.Feed && p.TargetPlayer!.Id == x.Id && p.ExpiresAt > now && !p.Helpers.Any()))
            .FirstOrDefaultAsync();

        return View(notifications);
    }
}
