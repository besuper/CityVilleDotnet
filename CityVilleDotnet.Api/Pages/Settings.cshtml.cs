using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CityVilleDotnet.Api.Pages;

[Authorize]
public class SettingsModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, CityVilleDbContext dbContext, IStringLocalizer<Resources.SharedResource> localizer) : PageModel
{
    [BindProperty]
    public FlashPlayerType FlashPlayer { get; set; }

    public bool DiscordEnabled { get; set; }
    public bool DiscordLinked { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null)
        {
            return RedirectToPage("/Account/Login");
        }

        return await LoadAsync(currentUser, ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null)
        {
            return RedirectToPage("/Account/Login");
        }

        if (!Enum.IsDefined(FlashPlayer))
        {
            return BadRequest();
        }

        currentUser.SetFlashPlayer(FlashPlayer);
        await userManager.UpdateAsync(currentUser);

        TempData["Success"] = localizer["SettingsSaved"].Value;

        return await LoadAsync(currentUser, ct);
    }

    public IActionResult OnPostLinkDiscord()
    {
        var redirectUrl = Url.Page("/Settings", "LinkDiscordCallback");
        var properties = signInManager.ConfigureExternalAuthenticationProperties(DiscordLogin.Scheme, redirectUrl, userManager.GetUserId(User));

        return Challenge(properties, DiscordLogin.Scheme);
    }

    public async Task<IActionResult> OnGetLinkDiscordCallbackAsync(CancellationToken ct)
    {
        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null)
        {
            return RedirectToPage("/Account/Login");
        }

        var info = await signInManager.GetExternalLoginInfoAsync(currentUser.Id);

        if (info is null)
        {
            TempData["Error"] = localizer["DiscordLinkFailed"].Value;
        }
        else
        {
            var result = await userManager.AddLoginAsync(currentUser, info);

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            if (result.Succeeded)
            {
                TempData["Success"] = localizer["DiscordLinked"].Value;
            }
            else
            {
                TempData["Error"] = localizer["DiscordAlreadyLinked"].Value;
            }
        }

        return await LoadAsync(currentUser, ct);
    }

    private async Task<IActionResult> LoadAsync(ApplicationUser currentUser, CancellationToken ct)
    {
        var player = await dbContext.Set<Player>()
            .AsNoTracking()
            .Where(x => x.AppUser!.Id == currentUser.Id)
            .Select(x => new { x.Username, x.Level, x.ProfilePictureUrl })
            .FirstOrDefaultAsync(ct);

        if (player is null)
        {
            return RedirectToPage("/Account/Login");
        }

        FlashPlayer = currentUser.FlashPlayer;
        DiscordEnabled = await signInManager.IsDiscordEnabledAsync();
        DiscordLinked = (await userManager.GetLoginsAsync(currentUser)).Any(x => x.LoginProvider == DiscordLogin.Scheme);

        ViewData["PlayerName"] = player.Username;
        ViewData["PlayerLevel"] = player.Level;
        ViewData["ProfilePictureUrl"] = player.ProfilePictureUrl ?? "/blank.png";

        return Page();
    }
}
