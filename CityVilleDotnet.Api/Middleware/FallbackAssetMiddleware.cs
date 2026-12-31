using System.Collections.Concurrent;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using Microsoft.AspNetCore.StaticFiles;
using SkiaSharp;

namespace CityVilleDotnet.Api.Middleware;

public class FallbackAssetMiddleware(
    RequestDelegate next,
    IWebHostEnvironment env,
    IConfiguration configuration,
    ILogger<FallbackAssetMiddleware> logger)
{
    private readonly Dictionary<string, string> _fallbacks = new(configuration.GetSection("assetFallbacks").Get<Dictionary<string, string>>() ?? [], StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<AssetPlaceholder, byte[]> _resizedPlaceholders = new();
    private readonly FileExtensionContentTypeProvider _contentTypes = new();

    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (context.Response.StatusCode != 404 || !context.Request.Path.StartsWithSegments("/assets"))
        {
            return;
        }

        var requestPath = context.Request.Path.Value!;

        if (!_contentTypes.TryGetContentType(requestPath, out var contentType))
        {
            return;
        }

        var placeholder = GetPlaceholder(requestPath);
        var file = Path.Combine(env.WebRootPath, placeholder.Path.TrimStart('/'));

        if (!File.Exists(file))
        {
            logger.LogError("Asset not found: {RequestPath}, and its placeholder doesn't exist: {PlaceholderFile}", requestPath.Sanitize(), file.Sanitize());
            return;
        }

        logger.LogWarning("Asset not found: {RequestPath}, serving placeholder: {PlaceholderFile}", requestPath.Sanitize(), file.Sanitize());

        context.Response.StatusCode = 200;
        context.Response.ContentType = contentType;
        context.Response.Headers.CacheControl = "private, max-age=3600";
        context.Response.Headers.Expires = DateTime.UtcNow.AddHours(1).ToString("R");

        if (placeholder.Height is null)
        {
            await context.Response.SendFileAsync(file);
        }
        else
        {
            var image = _resizedPlaceholders.GetOrAdd(placeholder, x => RenderPlaceholder(file, x.Height!.Value));
            await context.Response.Body.WriteAsync(image);
        }
    }

    private AssetPlaceholder GetPlaceholder(string requestPath)
    {
        if (_fallbacks.TryGetValue(requestPath, out var fallbackPath))
        {
            return new AssetPlaceholder(fallbackPath, null);
        }

        var extension = Path.GetExtension(requestPath).ToLowerInvariant();

        return GameSettingsManager.Instance.GetAssetPlaceholder(requestPath) ?? new AssetPlaceholder($"/assets/default{extension}", null);
    }

    private static byte[] RenderPlaceholder(string file, int height)
    {
        using var source = SKBitmap.Decode(file);
        using var resized = new SKBitmap(source.Width, height);
        using var canvas = new SKCanvas(resized);

        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, SKRect.Create(0, height - source.Height, source.Width, source.Height), SKSamplingOptions.Default);

        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }
}
