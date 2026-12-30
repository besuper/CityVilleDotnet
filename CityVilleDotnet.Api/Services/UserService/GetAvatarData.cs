using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

public class GetAvatarData(CityVilleDbContext context, IHttpContextAccessor httpContextAccessor) : AmfService<GetAvatarDataRequest>
{
    public override async Task<ASObject> HandlePacket(GetAvatarDataRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var players = await context.Set<Player>()
            .Where(x => request.UserIds.Contains(x.Snuid))
            .Select(x => new { x.Snuid, x.Username, x.ProfilePictureUrl })
            .ToListAsync(cancellationToken);

        var httpRequest = httpContextAccessor.HttpContext!.Request;
        var baseUrl = $"{httpRequest.Scheme}://{httpRequest.Host}{httpRequest.PathBase}";

        return new CityVilleResponse().Data(players.Select(x => new ASObject
        {
            ["uid"] = x.Snuid.ToString(),
            ["firstName"] = x.Username,
            ["name"] = x.Username,
            ["picture"] = $"{baseUrl}{x.ProfilePictureUrl ?? "/blank.png"}"
        }).ToList());
    }
}

public class GetAvatarDataRequest
{
    [AmfParam(0)] public int[] UserIds { get; set; } = [];
}

public class GetAvatarDataRequestValidator : AbstractValidator<GetAvatarDataRequest>
{
    public GetAvatarDataRequestValidator()
    {
        RuleFor(x => x.UserIds).Must(ids => ids.Length <= 100);
    }
}
