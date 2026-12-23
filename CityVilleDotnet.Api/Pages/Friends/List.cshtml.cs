using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CityVilleDotnet.Api.Pages.Friends;

[Authorize]
public class ListModel(UserManager<ApplicationUser> userManager, CityVilleDbContext dbContext, IStringLocalizer<Resources.SharedResource> localizer) : PageModel
{
    private const int PageSize = 12;

    public ApplicationUser? CurrentUser { get; set; }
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
        var user = await GetCurrentUserAsync(ct);

        if (user?.AppUser is null)
            return RedirectToPage("/Account/Login");

        CurrentUser = user.AppUser;
        AcceptedPage = Math.Max(1, acceptedPage);
        SentPage = Math.Max(1, sentPage);
        ReceivedPage = Math.Max(1, receivedPage);

        var allFriends = await dbContext.Set<Player>()
            .AsNoTracking()
            .Where(x => x.AppUser!.Id.Equals(CurrentUser.Id))
            .Include(x => x.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .SelectMany(x => x.Friends, (_, friend) => friend)
            .Where(x => x.FriendPlayer!.Snuid != -1)
            .Select(x => x.ToDto())
            .ToListAsync(ct);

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

        var excludedIds = user.Friends.Select(x => x.GetFriend().Id).Append(user.Id).ToList();

        SuggestedPlayers = await dbContext.Set<Player>()
            .AsNoTracking()
            .Where(x => x.Snuid != -1 && x.Level >= 5 && !excludedIds.Contains(x.Id))
            .OrderByDescending(x => x.LastTrackingTimestamp)
            .ThenByDescending(x => x.Xp)
            .Take(4)
            .Select(x => new FriendDto { UserName = x.Username, Level = x.Level, ProfilePictureUrl = x.ProfilePictureUrl })
            .ToListAsync(ct);

        ViewData["PlayerName"] = user.Username;
        ViewData["PlayerLevel"] = user.Level;
        ViewData["ProfilePictureUrl"] = user.ProfilePictureUrl ?? "/blank.png";

        return Page();
    }

    public async Task<IActionResult> OnPostAddFriend(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Username))
        {
            TempData["Error"] = localizer["FriendUsernameEmpty"].Value;
            return RedirectToPage("/Friends/List");
        }

        var player = await GetCurrentUserAsync(ct);

        if (player?.AppUser is null)
            return RedirectToPage("/Account/Login");

        CurrentUser = player.AppUser;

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

        ViewData["PlayerName"] = player.Username;
        ViewData["PlayerLevel"] = player.Level;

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

        var user = await GetCurrentUserAsync(ct);

        if (user?.AppUser is null) return RedirectToPage("/Account/Login");

        CurrentUser = user.AppUser;

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == user.Id && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendRequestNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == user.Id, ct);

        if (targetFriendship is null)
        {
            TempData["Error"] = localizer["FriendAcceptError"].Value;
            return RedirectToPage("/Friends/List");
        }

        friendship.Status = FriendshipStatus.Accepted;
        targetFriendship.Status = FriendshipStatus.Accepted;

        TempData["Success"] = localizer["FriendNowFriends", userName].Value;

        ViewData["PlayerName"] = user.Username;
        ViewData["PlayerLevel"] = user.Level;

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

        var user = await GetCurrentUserAsync(ct);

        if (user?.AppUser is null)
            return RedirectToPage("/Account/Login");

        CurrentUser = user.AppUser;

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == user.Id && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendRequestNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == user.Id, ct);

        dbContext.Set<Friend>().Remove(friendship);

        if (targetFriendship is not null)
            dbContext.Set<Friend>().Remove(targetFriendship);

        TempData["Success"] = localizer["FriendRequestRejected", userName].Value;

        ViewData["PlayerName"] = user.Username;
        ViewData["PlayerLevel"] = user.Level;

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

        var user = await GetCurrentUserAsync(ct);

        if (user?.AppUser is null)
            return RedirectToPage("/Account/Login");

        CurrentUser = user.AppUser;

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == user.Id && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendRequestNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .Include(x => x.Player)
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == user.Id, ct);

        dbContext.Set<Friend>().Remove(friendship);

        if (targetFriendship is not null) dbContext.Set<Friend>().Remove(targetFriendship);

        TempData["Success"] = localizer["FriendRequestCancelled", userName].Value;

        ViewData["PlayerName"] = user.Username;
        ViewData["PlayerLevel"] = user.Level;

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

        var user = await GetCurrentUserAsync(ct);

        if (user?.AppUser is null)
            return RedirectToPage("/Account/Login");

        CurrentUser = user.AppUser;

        var friendship = await dbContext.Set<Friend>()
            .Include(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.Player!.Id == user.Id && x.FriendPlayer!.Username == userName, ct);

        if (friendship is null)
        {
            TempData["Error"] = localizer["FriendNotFound"].Value;
            return RedirectToPage("/Friends/List");
        }

        var targetFriendship = await dbContext.Set<Friend>()
            .FirstOrDefaultAsync(x => x.Player!.Id == friendship.FriendPlayer!.Id && x.FriendPlayer!.Id == user.Id, ct);

        dbContext.Set<Friend>().Remove(friendship);

        if (targetFriendship is not null)
            dbContext.Set<Friend>().Remove(targetFriendship);

        TempData["Success"] = localizer["FriendRemoved", userName].Value;

        await dbContext.SaveChangesAsync(ct);
        return RedirectToPage("/Friends/List");
    }

    private async Task<Player?> GetCurrentUserAsync(CancellationToken ct)
    {
        CurrentUser = await userManager.GetUserAsync(User);

        if (CurrentUser is null)
            return null;

        return await dbContext.Set<Player>()
            .Include(x => x.AppUser)
            .Include(x => x.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.AppUser!.Id == CurrentUser.Id, ct);
    }
}
