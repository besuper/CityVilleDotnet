using System.Globalization;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using CityVilleDotnet.Common.Utils;

namespace CityVilleDotnet.Api.Pages;

[Authorize]
public class GameModel(UserManager<ApplicationUser> userManager, CityVilleDbContext dbContext, IConfiguration configuration) : PageModel
{
    public static List<string> PreloadAssets =
    [
        "dialogs/MarketAssets.swf", "dialogs/Market3Assets.swf", "dialogs/ASwingAssets.swf", "dialogs/ScrollingListAssets.swf", "dialogs/InventoryAssets.swf", "dialogs/QuestAssets.swf",
        "dialogs/TooltipAssets.swf", "dialogs/PopulationAssets.swf"
    ];

    public List<SocialNetworkUserDto> FriendList { get; set; } = [];
    public string Uid { get; set; } = "333";
    public string UserName { get; set; } = "Steve";
    public int Level { get; set; } = 1;
    public long ServerTime { get; set; } = 0;
    public string PictureUrl { get; set; } = "/blank.png";
    public bool UseSwf2Es { get; set; }

    public string GameLocale => LocaleUtils.GameLocales.Contains(Request.Cookies["gameLocale"] ?? "")
        ? Request.Cookies["gameLocale"]!
        : CultureInfo.CurrentCulture.Name.Replace("-", "_");

    public bool EnableCheat => configuration.GetValue<bool>("enableCheat");
    public Dictionary<string, object> RuntimeVars => configuration.GetSection("runtimeVars").GetChildren()
        .ToDictionary(x => x.Key, x => int.TryParse(x.Value, out var number) ? number : (object)(x.Value ?? string.Empty));
    public List<Experiment> Experiments => configuration.GetSection("experiments").Get<List<Experiment>>() ?? new List<Experiment>();

    private bool UseZCache => Request.Cookies["nativeFlash"] == "1" && !Request.Query.ContainsKey("disableCache") && !Request.Query.ContainsKey("rev");
    private bool _evictZCache;

    public async Task<IActionResult> OnGetAsync()
    {
        var currentUser = await userManager.GetUserAsync(User);

        if (currentUser is null)
            return RedirectToPage("/Account/Login");

        var zCacheVersion = configuration.GetValue<int>("zcacheVersion").ToString();

        if (UseZCache && Request.Cookies["zcacheVersion"] != zCacheVersion)
        {
            _evictZCache = true;
            Response.Cookies.Append("zcacheVersion", zCacheVersion, new CookieOptions { Path = "/", MaxAge = TimeSpan.FromDays(365), SameSite = SameSiteMode.Lax });
        }

        var user = await dbContext.Set<Player>()
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x!.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .FirstOrDefaultAsync(x => x.AppUser!.Id.Equals(currentUser.Id));

        ServerTime = ServerUtils.GetCurrentTime();
        UseSwf2Es = Request.Query.TryGetValue("player", out var flashPlayer) ? flashPlayer == "swf2es" : currentUser.FlashPlayer == FlashPlayerType.Swf2es;

        if (user is not null)
        {
            Uid = user.Snuid.ToString();
            UserName = user.Username;
            Level = user.Level;
            PictureUrl = user.ProfilePictureUrl ?? "/blank.png";
            FriendList = user.GetSocialNetworkUserFriendsList($"{Request.Scheme}://{Request.Host}{Request.PathBase}");
        }
        else
        {
            UserName = currentUser.UserName ?? "Unknown";
        }

        ViewData["PlayerName"] = UserName;
        ViewData["PlayerLevel"] = Level;
        ViewData["ProfilePictureUrl"] = PictureUrl;

        return Page();
    }

    public string BuildClientConfig()
    {
        return JsonSerializer.Serialize(new
        {
            uid = Uid,
            userName = UserName,
            level = Level,
            pictureUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}{PictureUrl}",
            loadStatsUrl = $"{Request.PathBase}/record_load_stats",
            fallbackPlayer = UseSwf2Es ? "swf2es" : "ruffle",
            friends = FriendList,
            runtimeVars = RuntimeVars,
            experiments = Experiments
        });
    }

    public string BuildFlashVars()
    {
        var locale = GameLocale;

        var flashVars = new Dictionary<string, string>()
        {
            ["optimizePreloader"] = "true",
            ["preImageCopy"] = "",
            ["preImageUrl"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/assets/Loader_europeandistrict_507.png",
            ["serverTime"] = $"{ServerTime}",
            ["swfLocation"] = "Game_rev2013.swf",
            ["zySnid"] = "0",
            ["zySnuid"] = $"{Uid}",
            ["zyUid"] = $"{Uid}",
            ["zyAuthHash"] = $"{Uid}",
            ["zySig"] = $"{Uid}",
            ["static_asset_prefix"] = "",
            ["app_fb_proxy_url"] = "",
            ["flashRevision"] = "26347",
            ["generateSchema"] = "1",
            ["sn_app_url"] = "",
            ["snapiEnable"] = "1",
            ["game_config_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/gameSettings_rev2013.xml?v=4",
            ["quest_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/questSettings_rev2013.xml?v=1",
            ["effects_config_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/effectsConfig.xml",
            ["creatives_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/creatives.xml?v=1",
            ["font_mapper_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/FontMapper.swf",
            ["localization_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/lang/locale_{locale}.swf",
            ["bootstrap_config_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/bootstrap.xml",
            ["amf_settings_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/settings_rev2013.amf.z",
            ["embedded_art_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/EmbeddedArt.swf",
            ["static_asset_urls"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/",
            ["asset_urls"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/",
            ["app_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/",
            ["asset_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/assets/",
            ["preloaded_asset_urls"] = string.Join(",", PreloadAssets.Select(x => $"{Request.Scheme}://{Request.Host}{Request.PathBase}/assets/{x}")),
            ["pollTimeSeconds"] = "1",
            ["locale"] = locale,
            ["secureRandFaultSampleRate"] = "1",
        };

        foreach (var param in Request.Query)
        {
            flashVars[param.Key] = param.Value.ToString();
        }

        if (UseZCache)
        {
            flashVars["zcache_gameswf_gamesettings"] = "true";
            flashVars["zcache_url"] = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/zcache/ZCache.swf";
            flashVars["zcache_namespace"] = "cityville";
            flashVars["zcache_max_frame_time"] = "12";

            if (_evictZCache)
            {
                flashVars["zcache_evict_keys"] = "*";
            }
        }

        return string.Join("&", flashVars.Select(kvp => $"{kvp.Key}={kvp.Value}"));
    }
}

public class Experiment
{
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("variant")] public int Variant { get; set; }
}