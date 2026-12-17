using FastEndpoints;
using FluorineFx.IO;
using FluorineFx;
using System.Collections.Frozen;
using System.Diagnostics;
using System.Reflection;
using Humanizer;
using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Common.GameWorlds;
using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Api.Services.QuestService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Features.Gateway.Endpoint;

internal sealed class GatewayService(IServiceProvider serviceProvider, CityVilleDbContext context, ILogger<GatewayService> logger) : EndpointWithoutRequest
{
    private static FrozenDictionary<string, Type> _handlerTypes = FrozenDictionary<string, Type>.Empty;

    public static void InitializeHandlers(Assembly assembly)
    {
        _handlerTypes = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(AmfService)))
            .Where(t => t.FullName is not null)
            .ToFrozenDictionary(t => t.FullName!);
    }

    internal static string ResolveMechanicHandler(string mechanicType)
    {
        return GameSettingsManager.GlobalTableModifierTypes.Contains(mechanicType) ? nameof(GlobalTableModifiers) : mechanicType.Pascalize();
    }

    public override void Configure()
    {
        Post("/flashservices/gateway.php");
        Options(x => x.WithMetadata(new RequestSizeLimitAttribute(1 * 1024 * 1024)));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (User.GetPlayerId() is not { } playerId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        using var ms = new MemoryStream();
        await HttpContext.Request.Body.CopyToAsync(ms, ct);
        ms.Position = 0;

        var deserializer = new AMFDeserializer(ms);
        var requestMessage = deserializer.ReadAMFMessage();

        if (requestMessage.Bodies.Count > 0)
        {
            var requestBody = requestMessage.Bodies[0];
            var responseUri = $"{requestBody.Response}/onResult";
            var targetUri = "null";

            logger.LogDebug("Response URI: {ResponseUri}, Target URI: {TargetUri}", responseUri, targetUri);

            var content = requestBody.Content as object[];

            if (content is null || content.Length < 2)
            {
                logger.LogWarning("Received empty content in request.");
                await WriteAmfResponseAsync(responseUri, targetUri, new CityVilleResponse().Error(GameErrorType.MissingData).ToObject(), ct);
                return;
            }

            object[]? parsedAmfContent = content[1] as object[];

            if (parsedAmfContent is null || parsedAmfContent.Length == 0)
            {
                logger.LogWarning("Received empty AMF content in request.");
                await WriteAmfResponseAsync(responseUri, targetUri, new CityVilleResponse().Error(GameErrorType.MissingData).ToObject(), ct);
                return;
            }

            var responses = new List<ASObject>();

            foreach (ASObject item in parsedAmfContent)
            {
                var parameters = item["params"] as object[];
                var functionName = item["functionName"] as string;
                var sequence = item["sequence"];

                if (parameters is null || functionName is null || sequence is null)
                {
                    logger.LogWarning("Received incomplete request item: {Item}", item);
                    responses.Add(new CityVilleResponse().Error(GameErrorType.MissingData).ToObject());
                    continue;
                }

                logger.LogDebug("Received request from {player} for {FunctionName} sequence {Sequence} parameters {parameters}", playerId, functionName, sequence, parameters);

                var startTime = Stopwatch.GetTimestamp();
                var handler = functionName;
                var clientRolls = GetClientRolls(item);
                var rollCounterBefore = clientRolls.Count > 0 ? await GetRollCounterAsync(playerId, ct) : 0;

                ASObject? response;

                try
                {
                    var nameParts = functionName.Split('.');
                    var packageName = nameParts[0];
                    var className = nameParts[1];
                    var upperClassName = className.Pascalize();

                    if (!_handlerTypes.ContainsKey($"CityVilleDotnet.Api.Services.{packageName}.{upperClassName}") && QuestSettingsManager.TaskActions.Contains(className))
                    {
                        logger.LogDebug("Handling task quest action {ClassName}", className);

                        var taskParams = new object[] { className };

                        parameters = taskParams.Append(parameters).ToArray();

                        packageName = "QuestService";
                        upperClassName = nameof(HandleQuestProgress);
                    }

                    if (packageName == "WorldService" && upperClassName == "PerformAction")
                    {
                        var actionType = (string)parameters[0];

                        upperClassName = actionType.Pascalize();
                    }

                    if (packageName == "GameMechanicService" && upperClassName == "PerformMechanicAction")
                    {
                        var mechanicType = (string)parameters[1];

                        upperClassName = ResolveMechanicHandler(mechanicType);
                    }

                    if (packageName == "GameMechanicService" && upperClassName == "PerformNeighborMechanicAction")
                    {
                        packageName = "NeighborAction";
                        upperClassName = ResolveMechanicHandler((string)parameters[1]);
                    }

                    handler = $"{packageName}.{upperClassName}";

                    context.ChangeTracker.Clear();

                    using var worldUpdateTracker = new WorldUpdateTracker(context);

                    response = await InvokeHandlePacketAsync($"CityVilleDotnet.Api.Services.{packageName}.{upperClassName}", parameters, playerId, ct);

                    if (response is null)
                    {
                        logger.LogError("Something went wrong while processing the request. {PackageName}.{UpperClassName}", packageName, upperClassName);
                        logger.LogError("Parameters {Objects}", (object?)parameters);

                        response = CreateEmptyResponse();
                    }

                    await worldUpdateTracker.AppendToAsync(response, ct);
                }
                catch (DomainException de)
                {
                    logger.LogError("Domain exception for {FunctionName} Reason: {Errors} Message: {Message} with params {@Params}", functionName, de.Reason, de.ClientMessage, parameters);

                    response = new CityVilleResponse().Error(de.Reason).ErrorMessage(de.ClientMessage).ToObject();
                }
                catch (ValidationException ve)
                {
                    var errors = string.Join("; ", ve.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}"));
                    logger.LogWarning("Validation failed for {FunctionName}: {Errors}", functionName, errors);

                    response = new CityVilleResponse().Error(GameErrorType.InvalidData).ErrorMessage(errors).ToObject();
                }
                catch (Exception) when (ct.IsCancellationRequested)
                {
                    logger.LogWarning("Function {FunctionName} with params {@Params} canceled", functionName, parameters);
                    return;
                }
                catch (Exception e)
                {
                    logger.LogError(e, "Error processing request for function {FunctionName} with params {@Params}", functionName, parameters);

                    response = new CityVilleResponse().Error(GameErrorType.InvalidData).ToObject();
                }

                logger.LogInformation("Handled request from {player} for {FunctionName} ({Handler}) sequence {Sequence} in {ElapsedMs} ms", playerId, functionName, handler, sequence, (int)Stopwatch.GetElapsedTime(startTime).TotalMilliseconds);

                await DebugEnergyDeltasAsync(item, playerId, handler, sequence, ct);

                if (clientRolls.Count > 0)
                {
                    await DebugClientRollsAsync(clientRolls, rollCounterBefore, playerId, handler, sequence, ct);
                }

                responses.Add(response);
            }

            var emsg = new CityVilleResponse().Data(responses).ToObject();

            await WriteAmfResponseAsync(responseUri, targetUri, emsg, ct);
        }
    }
    
    // TODO: Remove when energy is stable
    private async Task DebugEnergyDeltasAsync(ASObject item, Guid playerId, string handler, object sequence, CancellationToken ct)
    {
        if (!item.TryGetValue("meta", out var meta) || meta is not ASObject metaObject || !metaObject.TryGetValue("energyDeltas", out var energyDeltas) || energyDeltas is not object[] { Length: > 0 } deltas)
        {
            return;
        }

        var clientDeltas = deltas.OfType<ASObject>().Select(d => $"{d["delta"]} {string.Join('/', (d["tracking"] as object[] ?? []).OfType<string>().Where(t => t.Length > 0))}");

        var server = await context.Set<Player>()
            .Where(p => p.Id == playerId)
            .Select(p => new { p.Energy, p.TimeBeforeNextEnergy })
            .FirstOrDefaultAsync(ct);

        logger.LogInformation("Energy deltas from {player} with {Handler} sequence {Sequence}: client [{ClientDeltas}] server stored {Energy} timeBeforeNextEnergy {TimeBeforeNextEnergy}",
            playerId, handler, sequence, string.Join(", ", clientDeltas), server?.Energy, server?.TimeBeforeNextEnergy);
    }

    private static List<ASObject> GetClientRolls(ASObject item)
    {
        if (!item.TryGetValue("meta", out var meta) || meta is not ASObject metaObject || !metaObject.TryGetValue("secureRands", out var secureRands) || secureRands is not ASObject rands || !rands.TryGetValue("global", out var rolls))
        {
            return [];
        }

        return (rolls as object[] ?? []).OfType<ASObject>().ToList();
    }

    private Task<int> GetRollCounterAsync(Guid playerId, CancellationToken ct)
    {
        return context.Set<Player>().Where(p => p.Id == playerId).Select(p => p.RollCounter).FirstOrDefaultAsync(ct);
    }

    // TODO: Remove when doobers is stable
    private async Task DebugClientRollsAsync(List<ASObject> clientRolls, int rollCounterBefore, Guid playerId, string handler, object sequence, CancellationToken ct)
    {
        var rollCounterAfter = await GetRollCounterAsync(playerId, ct);
        var firstClientCounter = Convert.ToInt32(clientRolls[0]["counter"]);
        var lastClientCounter = Convert.ToInt32(clientRolls[^1]["counter"]);

        var isInSync = firstClientCounter == rollCounterBefore + 1 || lastClientCounter == rollCounterBefore;
        var rolls = string.Join(", ", clientRolls.Select(r => $"{r["counter"]}={r["result"]} {r["name"]}/{r["context"]}"));

        logger.Log(isInSync ? LogLevel.Information : LogLevel.Warning, "Secure rands {SyncState} from {player} with {Handler} sequence {Sequence}: client [{ClientRolls}] server rollCounter {RollCounterBefore} -> {RollCounterAfter}",
            isInSync ? "in sync" : "DESYNC", playerId, handler, sequence, rolls, rollCounterBefore, rollCounterAfter);
    }

    private async Task WriteAmfResponseAsync(string responseUri, string targetUri, ASObject emsg, CancellationToken ct)
    {
        var responseMessage = new AMFMessage(3);
        responseMessage.AddBody(new AMFBody(responseUri, targetUri, emsg));

        using var outputStream = new MemoryStream();
        var serializer = new AMFSerializer(outputStream);
        serializer.WriteMessage(responseMessage);

        HttpContext.Response.ContentType = "application/x-amf";
        await HttpContext.Response.Body.WriteAsync(outputStream.ToArray(), ct);
    }

    private async Task<ASObject?> InvokeHandlePacketAsync(string className, object parameter, Guid userId, CancellationToken cancellationToken)
    {
        if (!_handlerTypes.TryGetValue(className, out var classType))
            return null;

        var instance = (AmfService)serviceProvider.GetRequiredService(classType);
        instance.ServiceProvider = serviceProvider;

        return await instance.HandlePacket((object[])parameter, userId, cancellationToken);
    }

    public static ASObject CreateEmptyResponse()
    {
        return new CityVilleResponse();
    }
}