using System.Globalization;
using System.IO.Compression;
using System.Threading.RateLimiting;
using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Api.Common.Logging;
using CityVilleDotnet.Api.Common.Social;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CityVilleDotnet.Api.Data;
using CityVilleDotnet.Api.Middleware;
using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Common.Global;
using CityVilleDotnet.Common.Utils;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder();

builder.Services.AddDbContextPool<CityVilleDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;

        options.User.RequireUniqueEmail = false;
    })
    .AddEntityFrameworkStores<CityVilleDbContext>()
    .AddClaimsPrincipalFactory<PlayerClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
});

var discordClientId = builder.Configuration["Discord:ClientId"];

if (!string.IsNullOrEmpty(discordClientId))
{
    builder.Services.AddAuthentication().AddDiscord(options =>
    {
        options.ClientId = discordClientId;
        options.ClientSecret = builder.Configuration["Discord:ClientSecret"]!;
        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Events.OnRemoteFailure = context =>
        {
            var callback = context.Properties?.RedirectUri ?? "/Account/ExternalLogin?handler=Callback";
            context.Response.Redirect(QueryHelpers.AddQueryString(callback, "remoteError", context.Failure?.Message ?? "error"));
            context.HandleResponse();
            return Task.CompletedTask;
        };
    });
}

builder.Services.AddScoped<PlayerRegistrationService>();
builder.Services.AddSingleton<ProfilePictureStorage>();
builder.Services.AddSingleton<FeedTextRenderer>();
builder.Services.AddHostedService<SocialPostCleanupService>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IAuthorizationHandler, AdminAuthorizationHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AdminPolicy.Name, policy => policy.RequireAuthenticatedUser().AddRequirements(new AdminRequirement()));

builder.Services.AddSingleton<LogFileReader>();

builder.Services.AddRazorPages(options => options.Conventions.AuthorizeFolder("/Admin", AdminPolicy.Name)).AddViewLocalization();
builder.Services.AddFastEndpoints();
builder.Services.AddHttpContextAccessor();

builder.Services.ConfigureHttpJsonOptions(options => { options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()); });
builder.Services.Configure<JsonOptions>(options => { options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); });

builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(o => o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

builder.Services.AddLocalization();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = LocaleUtils.SupportedLocales.Select(x => new CultureInfo(x)).ToList();

    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

var executingAssembly = Assembly.GetExecutingAssembly();
var serviceTypes = executingAssembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(AmfService)));

foreach (var type in serviceTypes)
{
    builder.Services.AddScoped(type);
}

GatewayService.InitializeHandlers(executingAssembly);

builder.Services.AddValidatorsFromAssembly(executingAssembly);

ValidatorOptions.Global.LanguageManager.Culture = new System.Globalization.CultureInfo("en");

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["text/xml", "application/xml", "application/x-amf"]);
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path.StartsWith("/assets", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".swf", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith("gateway.php", StringComparison.OrdinalIgnoreCase)
           )
        {
            return RateLimitPartition.GetNoLimiter(string.Empty);
        }

        var remoteIp = context.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
                       ?? context.Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',', StringSplitOptions.TrimEntries).FirstOrDefault()
                       ?? context.Connection.RemoteIpAddress?.ToString()
                       ?? "unknown";

        if (HttpMethods.IsPost(context.Request.Method) && path.Equals("/Account/Register", StringComparison.OrdinalIgnoreCase))
        {
            return RateLimitPartition.GetFixedWindowLimiter($"register:{remoteIp}", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0
            });
        }

        return RateLimitPartition.GetFixedWindowLimiter(remoteIp, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 50,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

builder.Host.UseSerilog((context, configuration) => configuration.ReadFrom.Configuration(context.Configuration));

var app = builder.Build();

var forwardedHeaders = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedProto };
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

app.UseExceptionHandler("/Error");

app.UseResponseCompression();

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/assets") && !(await ctx.AuthenticateAsync()).Succeeded)
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        ctx.Response.Headers.CacheControl = "no-store";
        return;
    }

    await next(ctx);
});

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.Context.Request.Path.StartsWithSegments("/assets"))
        {
            ctx.Context.Response.Headers.CacheControl = "private, max-age=2592000";
        }
        else if (ctx.File.Name.EndsWith(".xml") || ctx.File.Name.EndsWith(".amf.z"))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
});
app.UseMiddleware<FallbackAssetMiddleware>();
app.UseRateLimiter();
app.UseRouting();
app.MapGet("/", () => Results.Redirect("/Game"));
app.MapRazorPages();
app.UseAuthentication();
app.UseAuthorization();

app.UseFastEndpoints();

var options = app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>();
app.UseRequestLocalization(options.Value);

StaticLogger.Configure(app.Services.GetRequiredService<ILoggerFactory>());

using var scope = app.Services.CreateScope();
await using var context = scope.ServiceProvider.GetRequiredService<CityVilleDbContext>();
await context.Database.MigrateAsync();

var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

ServerUtils.CheckRequiredFiles(logger);

GameSettingsManager.Instance.Initialize(scope.ServiceProvider.GetRequiredService<ILogger<GameSettingsManager>>());
GameSettingsManager.Instance.ApplySunsetOverrides(app.Configuration["runtimeVars:SUNSET_OVERRIDES"]);
GameSettingsManager.Instance.LoadWeatherForecast(app.Configuration["runtimeVars:WEATHER"]);
GameSettingsManager.Instance.LoadRuntimeVars(app.Configuration.GetSection("runtimeVars").GetChildren().ToDictionary(x => x.Key, x => x.Value ?? string.Empty));
GameSettingsManager.Instance.LoadExperiments((app.Configuration.GetSection("experiments").Get<List<Experiment>>() ?? []).ToDictionary(x => x.Name, x => x.Variant));
QuestSettingsManager.Instance.Initialize(scope.ServiceProvider.GetRequiredService<ILogger<QuestSettingsManager>>());

await SamanthaSeeder.SeedAsync(app.Services);

logger.LogInformation("Version {InformationalVersion} loaded", Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

app.Run();