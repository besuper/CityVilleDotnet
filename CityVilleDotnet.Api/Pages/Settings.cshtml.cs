using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CityVilleDotnet.Api.Pages;

[Authorize]
public class SettingsModel(UserManager<ApplicationUser> userManager, CityVilleDbContext dbContext, IStringLocalizer<Resources.SharedResource> localizer) : PageModel
{
    [BindProperty]
    public FlashPlayerType FlashPlayer { get; set; }

    public string? SuccessMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null)
        {
            return RedirectToPage("/Account/Login");
        }

        FlashPlayer = currentUser.FlashPlayer;

        return await LoadNavbarAsync(currentUser.Id, ct);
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

        SuccessMessage = localizer["SettingsSaved"];

        return await LoadNavbarAsync(currentUser.Id, ct);
    }

    private async Task<IActionResult> LoadNavbarAsync(string userId, CancellationToken ct)
    {
        var player = await dbContext.Set<Player>()
            .AsNoTracking()
            .Where(x => x.AppUser!.Id == userId)
            .Select(x => new { x.Username, x.Level, x.ProfilePictureUrl })
            .FirstOrDefaultAsync(ct);

        if (player is null)
        {
            return RedirectToPage("/Account/Login");
        }

        ViewData["PlayerName"] = player.Username;
        ViewData["PlayerLevel"] = player.Level;
        ViewData["ProfilePictureUrl"] = player.ProfilePictureUrl ?? "/blank.png";

        return Page();
    }
}
