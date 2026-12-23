using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CityVilleDotnet.Api.Pages.Friends;

[Authorize]
public class ListModel(CityVilleDbContext dbContext, IStringLocalizer<Resources.SharedResource> localizer) : PageModel
{
    private const int PageSize = 12;

    public List<FriendDto> SuggestedPlayers { get; set; } = [];
    public List<FriendDto> AcceptedFriends { get; set; } = [];
    public List<FriendDto> SentFriends { get; set; } = [];
    public List<FriendDto> ReceivedFriends { get; set; } = [];

    public int AcceptedTotalCount { get; set; }
    public int SentTotalCount { get; set; }
    public int ReceivedTotalCount { get; set; }

    public int AcceptedPage { get; set; } = 1;
    public int SentPage { get; set; } = 1;
    public int ReceivedPage { get; set; } = 1;

    public int AcceptedTotalPages => (int)Math.Ceiling(AcceptedTotalCount / (double)PageSize);
    public int SentTotalPages => (int)Math.Ceiling(SentTotalCount / (double)PageSize);
    public int ReceivedTotalPages => (int)Math.Ceiling(ReceivedTotalCount / (double)PageSize);

    [BindProperty] public string? Username { get; set; }

    public async Task<IActionResult> OnGetAsync(int acceptedPage = 1, int sentPage = 1, int receivedPage = 1, CancellationToken ct = default)
    {
        var playerId = User.GetPlayerId();

        var player = await dbContext.Set<Player>()
            .AsNoTracking()
            .Include(x => x.Friends.Where(f => f.FriendPlayer!.Snuid != -1))
            .ThenInclude(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Id == playerId, ct);

        if (player is null)
        {
            return RedirectToPage("/Account/Login");
        }

        AcceptedPage = Math.Max(1, acceptedPage);
        SentPage = Math.Max(1, sentPage);
        ReceivedPage = Math.Max(1, receivedPage);

        var allFriends = player.Friends.Select(x => x.ToDto()).ToList();

        var accepted = allFriends.Where(x => x.Status == FriendshipStatus.Accepted).OrderBy(x => x.UserName).ToList();
        var sent = allFriends.Where(x => x.Status == FriendshipStatus.Pending && !x.Requested).OrderBy(x => x.UserName).ToList();
        var received = allFriends.Where(x => x.Status == FriendshipStatus.Pending && x.Requested).OrderBy(x => x.UserName).ToList();

        AcceptedTotalCount = accepted.Count;
        SentTotalCount = sent.Count;
        ReceivedTotalCount = received.Count;

        AcceptedFriends = accepted
            .Skip((AcceptedPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        SentFriends = sent
            .Skip((SentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        ReceivedFriends = received
            .Skip((ReceivedPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var excludedIds = player.Friends.Select(x => x.GetFriend().Id).Append(player.Id).ToList();

        SuggestedPlayers = await dbContext.Set<Player>()
            .AsNoTracking()
            .Where(x => x.Snuid != -1 && x.Level >= 5 && !excludedIds.Contains(x.Id))
            .OrderByDescending(x => x.LastTrackingTimestamp)
            .ThenByDescending(x => x.Xp)
            .Take(4)
            .Select(x => new FriendDto { UserName = x.Username, Level = x.Level, ProfilePictureUrl = x.ProfilePictureUrl })
            .ToListAsync(ct);

        ViewData["PlayerName"] = player.Username;
        ViewData["PlayerLevel"] = player.Level;
        ViewData["ProfilePictureUrl"] = player.ProfilePictureUrl ?? "/blank.png";

        return Page();
    }

    public async Task<IActionResult> OnPostAddFriend(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Username))
        {
            TempData["Error"] = localizer["FriendUsernameEmpty"].Value;
            return RedirectToPage("/Friends/List");
        }

        var playerId = User.GetPlayerId();

        var player = await dbContext.Set<Player>()
            .Include(x => x.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Id == playerId, ct);

        if (player is null)
        {
            return RedirectToPage("/Account/Login");
        }

        var targetPlayer = await dbContext.Set<Player>().FirstOrDefaultAsync(x => x.Username == Username, ct);

        if (targetPlayer is null)
        {
            TempData["Error"] = localizer["FriendUserNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        if (targetPlayer.Id == player.Id)
        {
            TempData["Error"] = localizer["FriendCannotAddSelf"].Value;
            return RedirectToPage("/Friends/List");
        }

        if (player.HasFriend(targetPlayer))
        {
            TempData["Error"] = localizer["FriendAlreadyInList"].Value;
            return RedirectToPage("/Friends/List");
        }

        player.SendFriendRequest(targetPlayer);

        TempData["Success"] = localizer["FriendRequestSent", Username].Value;

        await dbContext.SaveChangesAsync(ct);

        return RedirectToPage("/Friends/List");
    }

    public async Task<IActionResult> OnGetAccept(string userName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            TempData["Error"] = localizer["FriendInvalidUsername"].Value;
            return RedirectToPage("/Friends/List");
        }

        if (User.GetPlayerId() is not { } playerId)
        {
            return RedirectToPage("/Account/Login");
        }

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == playerId && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendRequestNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == playerId, ct);

        if (targetFriendship is null)
        {
            TempData["Error"] = localizer["FriendAcceptError"].Value;
            return RedirectToPage("/Friends/List");
        }

        friendship.Status = FriendshipStatus.Accepted;
        targetFriendship.Status = FriendshipStatus.Accepted;

        TempData["Success"] = localizer["FriendNowFriends", userName].Value;

        await dbContext.SaveChangesAsync(ct);

        return RedirectToPage("/Friends/List");
    }

    public async Task<IActionResult> OnGetReject(string userName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            TempData["Error"] = localizer["FriendInvalidUsername"].Value;
            return RedirectToPage("/Friends/List");
        }

        if (User.GetPlayerId() is not { } playerId)
        {
            return RedirectToPage("/Account/Login");
        }

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == playerId && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendRequestNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == playerId, ct);

        dbContext.Set<Friend>().Remove(friendship);

        if (targetFriendship is not null)
            dbContext.Set<Friend>().Remove(targetFriendship);

        TempData["Success"] = localizer["FriendRequestRejected", userName].Value;

        await dbContext.SaveChangesAsync(ct);
        return RedirectToPage("/Friends/List");
    }

    public async Task<IActionResult> OnGetCancel(string userName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            TempData["Error"] = localizer["FriendInvalidUsername"].Value;
            return RedirectToPage("/Friends/List");
        }

        if (User.GetPlayerId() is not { } playerId)
        {
            return RedirectToPage("/Account/Login");
        }

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == playerId && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendRequestNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == playerId, ct);

        dbContext.Set<Friend>().Remove(friendship);

        if (targetFriendship is not null) dbContext.Set<Friend>().Remove(targetFriendship);

        TempData["Success"] = localizer["FriendRequestCancelled", userName].Value;

        await dbContext.SaveChangesAsync(ct);
        return RedirectToPage("/Friends/List");
    }

    public async Task<IActionResult> OnGetRemove(string userName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            TempData["Error"] = localizer["FriendInvalidUsername"].Value;
            return RedirectToPage("/Friends/List");
        }

        if (User.GetPlayerId() is not { } playerId)
        {
            return RedirectToPage("/Account/Login");
        }

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == playerId && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == playerId, ct);

        dbContext.Set<Friend>().Remove(friendship);

        if (targetFriendship is not null)
            dbContext.Set<Friend>().Remove(targetFriendship);

        TempData["Success"] = localizer["FriendRemoved", userName].Value;

        await dbContext.SaveChangesAsync(ct);
        return RedirectToPage("/Friends/List");
    }
}
