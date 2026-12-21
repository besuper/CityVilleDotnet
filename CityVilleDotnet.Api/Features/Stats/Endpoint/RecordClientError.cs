using CityVilleDotnet.Api.Common.Identity;
using FastEndpoints;
using FluentValidation;

namespace CityVilleDotnet.Api.Features.Stats.Endpoint;

internal sealed class RecordClientError(ILogger<RecordClientError> logger) : Endpoint<RecordClientErrorRequest>
{
    public override void Configure()
    {
        Post("/record_client_error");
    }

    public override async Task HandleAsync(RecordClientErrorRequest req, CancellationToken ct)
    {
        if (HttpContext.User.GetPlayerId() is not { } playerId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        logger.LogError("Client error from {player} with {FlashPlayer} {Type}: {Details}", playerId, req.FlashPlayer, req.Type, string.Join(" | ", req.Details));

        await Send.OkAsync(cancellation: ct);
    }
}

internal sealed class RecordClientErrorRequest
{
    public string FlashPlayer { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public List<string> Details { get; set; } = [];
}

internal sealed class RecordClientErrorRequestValidator : Validator<RecordClientErrorRequest>
{
    public RecordClientErrorRequestValidator()
    {
        RuleFor(x => x.FlashPlayer).Must(x => x is "native" or "ruffle" or "swf2es");
        RuleFor(x => x.Type).NotEmpty().MaximumLength(64).Matches("^[A-Za-z0-9_]+$");
        RuleFor(x => x.Details).NotNull().Must(x => x.Count <= 6);
        RuleForEach(x => x.Details).NotNull().MaximumLength(2000);
    }
}
