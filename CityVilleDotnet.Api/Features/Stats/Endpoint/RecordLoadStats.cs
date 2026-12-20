using CityVilleDotnet.Api.Common.Identity;
using FastEndpoints;
using FluentValidation;

namespace CityVilleDotnet.Api.Features.Stats.Endpoint;

internal sealed class RecordLoadStats(ILogger<RecordLoadStats> logger) : Endpoint<RecordLoadStatsRequest>
{
    public override void Configure()
    {
        Post("/record_load_stats");
    }

    public override async Task HandleAsync(RecordLoadStatsRequest req, CancellationToken ct)
    {
        if (HttpContext.User.GetPlayerId() is not { } playerId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        logger.LogInformation("Load stats from {player} with {FlashPlayer} completed {Completed}: {Steps}", playerId, req.FlashPlayer, req.Completed, string.Join(",", req.Steps.Select(x => $"{x.Name}={x.Ms}")));

        await Send.OkAsync(cancellation: ct);
    }
}

internal sealed class RecordLoadStatsRequest
{
    public string FlashPlayer { get; set; } = string.Empty;
    public bool Completed { get; set; }
    public List<LoadStep> Steps { get; set; } = [];
}

internal sealed class LoadStep
{
    public string Name { get; set; } = string.Empty;
    public int Ms { get; set; }
}

internal sealed class RecordLoadStatsRequestValidator : Validator<RecordLoadStatsRequest>
{
    public RecordLoadStatsRequestValidator()
    {
        RuleFor(x => x.FlashPlayer).Must(x => x is "native" or "ruffle" or "swf2es");
        RuleFor(x => x.Steps).NotNull().Must(x => x.Count <= 200);
        RuleForEach(x => x.Steps).ChildRules(step =>
        {
            step.RuleFor(x => x.Name).NotEmpty().MaximumLength(64).Matches("^[A-Za-z0-9_]+$");
            step.RuleFor(x => x.Ms).InclusiveBetween(0, 3_600_000);
        });
    }
}