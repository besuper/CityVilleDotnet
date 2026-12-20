using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.VisitorService;

public class Help(CityVilleDbContext context, ILogger<Help> logger) : AmfService<HelpRequest>
{
    public override async Task<ASObject> HandlePacket(HelpRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        logger.LogDebug("Received visitor help from {UserId}: {RequestName} {RequestType}", playerId, request.Name, request.Type);

        // TODO: Improve this query
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x!.VisitorHelpOrders)
            .Include(x => x.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .ThenInclude(x => x!.VisitorHelpOrders)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Friends)
            .ThenInclude(x => x.FriendPlayer)
            .ThenInclude(x => x!.Worlds.Where(w => w.Type == WorldType.Main))
            .ThenInclude(x => x.Objects.Where(o => request.HelpParams.HelpTargets.Contains(o.WorldFlatId)))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var reputation = 0;
        var coins = 0;
        var goods = 0;

        var settings = GameSettingsManager.Instance.GetSettings();

        switch (request.Type)
        {
            case "residenceCollectRent":
                reputation = settings.FriendVisitResidenceRepGain;
                coins = settings.FriendHelpDefaultCoinReward;
                break;
            case "wildernessClear":
                reputation = settings.FriendVisitWildernessRepGain;
                coins = settings.FriendHelpDefaultCoinReward;
                break;
            case "businessSendTour":
            case "hotelCheckIn":
                reputation = settings.FriendVisitBusinessRepGain;
                coins = settings.FriendHelpDefaultCoinReward;
                break;
            case "constructionSiteConstruct":
            case "constructionSiteAccel":
                reputation = settings.FriendVisitConstructionRepGain;
                coins = settings.FriendHelpDefaultCoinReward;
                break;
            case "plotHarvest":
                reputation = settings.FriendVisitPlotRepGain;
                goods = settings.FriendHelpDefaultGoodsReward;
                break;
            case "plotWater":
            case "plotRevive":
                reputation = settings.FriendVisitPlotRepGain;
                coins = settings.FriendHelpDefaultCoinReward;
                break;
            case "shipHarvest":
                reputation = settings.FriendVisitShipRepGain;
                goods = settings.FriendHelpDefaultGoodsReward;
                break;
            case "shipWater":
            case "shipRevive":
                reputation = settings.FriendVisitShipRepGain;
                coins = settings.FriendHelpDefaultCoinReward;
                break;
            default:
                throw new Exception($"Not implemented help type {request.Type}");
        }

        var targetFriend = player.Friends.FirstOrDefault(x => x.GetFriend().Snuid == Convert.ToInt32(request.HelpParams.RecipientId));

        if (targetFriend?.FriendPlayer is null) throw new Exception($"Can't find friend with recipientId {request.HelpParams.RecipientId}");
        if (targetFriend.EnergyLeft <= 0) return GatewayService.CreateEmptyResponse();

        player.HandleQuestsProgress("visitorHelp", request.Type);
        player.HandleQuestsProgress("publicVisitorHelpTypeGlobal", request.Type);

        var world = targetFriend.FriendPlayer.GetWorldByType(WorldType.Main) ?? throw new Exception("Main world not loaded");

        // GameQuestUtility::countNeighborVisitActionHelper
        string[] questActions = request.Type switch
        {
            "residenceCollectRent" => ["harvestNeighborResidenceByName", "harvestNeighborResidenceByRegEx"],
            "plotHarvest" or "shipHarvest" => ["harvestNeighborPlotByName"],
            "businessSendTour" => ["sendTourNeighborBusinessByName", "sendTourNeighborBusinessByRegEx"],
            "hotelCheckIn" => ["hotelCheckIn"],
            _ => []
        };

        if (questActions.Length > 0)
        {
            foreach (var targetId in request.HelpParams.HelpTargets)
            {
                var obj = world.GetBuildingById(targetId);

                if (obj is null)
                {
                    logger.LogError("Can't send visitor help for {HelpParamsRecipientId} on building ID {TargetId}", request.HelpParams.RecipientId, targetId);
                    return new CityVilleResponse().Error(GameErrorType.InvalidData);
                }

                foreach (var questAction in questActions)
                {
                    player.HandleQuestsProgress(questAction, itemName: obj.GetItemName());
                }
            }
        }

        var visitedBuilding = request.Type == "businessSendTour" ? world.GetBuildingById(request.HelpParams.HelpTargets.FirstOrDefault()) : null;

        if (visitedBuilding is null || !player.CollectNeighborVisitRewards(visitedBuilding))
        {
            player.AddCoins(coins);
            player.AddGoods(goods);
            player.AddSocialXp(reputation);
        }

        targetFriend.EnergyLeft -= 1;

        var newOrder = false;

        var timeSent = request.HelpParams.TimeSent ?? ServerUtils.GetCurrentTimeSeconds();

        // Create batch visitor help order
        // Order reset with energy reset or if the batch is accepted
        var senderHelpOrder = player.VisitorHelpOrders.FirstOrDefault(x =>
            x.TransmissionStatus == TransmissionStatus.Sent &&
            x.OrderState == OrderState.Pending &&
            x.SenderId == request.HelpParams.SenderId &&
            x.RecipientId == request.HelpParams.RecipientId);

        if (senderHelpOrder is null)
        {
            senderHelpOrder = new VisitorHelpOrder
            {
                SenderId = request.HelpParams.SenderId,
                RecipientId = request.HelpParams.RecipientId,
                Status = VisitorHelpStatus.Unclaimed,
                OrderState = OrderState.Pending,
                OrderType = OrderType.VisitorHelp,
                TransmissionStatus = TransmissionStatus.Sent,
                TimeSent = timeSent,
                HelpTargets = request.HelpParams.HelpTargets
            };

            newOrder = true;
        }
        else
        {
            senderHelpOrder.HelpTargets = senderHelpOrder.HelpTargets.Concat(request.HelpParams.HelpTargets).ToArray();
        }

        var receiveHelpOrder = targetFriend.FriendPlayer.VisitorHelpOrders.FirstOrDefault(x =>
            x.TransmissionStatus == TransmissionStatus.Received &&
            x.OrderState == OrderState.Pending &&
            x.SenderId == request.HelpParams.SenderId &&
            x.RecipientId == request.HelpParams.RecipientId);

        if (receiveHelpOrder is null)
        {
            receiveHelpOrder = new VisitorHelpOrder
            {
                SenderId = request.HelpParams.SenderId,
                RecipientId = request.HelpParams.RecipientId,
                Status = VisitorHelpStatus.Unclaimed,
                OrderState = OrderState.Pending,
                OrderType = OrderType.VisitorHelp,
                TransmissionStatus = TransmissionStatus.Received,
                TimeSent = timeSent,
                HelpTargets = request.HelpParams.HelpTargets
            };

            newOrder = true;
        }
        else
        {
            receiveHelpOrder.HelpTargets = receiveHelpOrder.HelpTargets.Concat(request.HelpParams.HelpTargets).ToArray();
        }

        if (newOrder)
        {
            targetFriend.FriendPlayer.AddVisitorHelpOrder(receiveHelpOrder);
            player.AddVisitorHelpOrder(senderHelpOrder);
        }

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class HelpRequest
{
    [AmfParam(0)] public string Name { get; set; } = string.Empty;
    [AmfParam(1)] public string Type { get; set; } = string.Empty;
    [AmfParam(2)] public HelpParamsRequest HelpParams { get; set; } = new();
}

public class HelpParamsRequest
{
    [AmfParam("senderID")] public string SenderId { get; set; } = string.Empty;
    [AmfParam("recipientID")] public string RecipientId { get; set; } = string.Empty;
    [AmfParam("helpTargets")] public int[] HelpTargets { get; set; } = [];
    [AmfParam("timeSent")] public long? TimeSent { get; set; }
}