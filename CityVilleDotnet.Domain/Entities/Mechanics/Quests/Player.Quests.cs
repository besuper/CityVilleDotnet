using CityVilleDotnet.Common.Global;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.GameEntities;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void HandleQuestsProgress(string actionType, string? className = null, string? itemName = null, int amount = 1, List<WorldObject>? storedObjects = null)
    {
        if (StaticLogger.IsReady()) StaticLogger.Current.LogDebug("Handle quest actionType = {ActionType}, className = {ClassName}, itemName = {ItemName}, amount = {Amount}", actionType, className, itemName, amount);

        var calculatedResults = new Dictionary<string, int>();

        foreach (var quest in Quests.Where(x => x.QuestType == QuestType.Active))
        {
            var questItem = QuestSettingsManager.Instance.GetItem(quest.Name);

            if (questItem is null) continue;

            var index = -1;

            foreach (var task in questItem.Tasks.Tasks)
            {
                index++;

                if (quest.Progress[index] + quest.Purchased[index] >= int.Parse(task.Total)) continue;

                // GameQuestUtility::isQuestTaskAutoComplete
                if (task.AutoComplete)
                {
                    quest.Progress[index] = int.Parse(task.Total);
                    continue;
                }

                var actionTask = task.Action;
                var taskType = task.Type ?? "";
                var splitType = taskType.Contains(',') ? taskType.Split(',') : null;

                var gameItem = itemName is not null ? GameSettingsManager.Instance.GetItem(itemName) : null;

                // When user performs an action
                if (!string.IsNullOrEmpty(actionType) && actionTask.Equals(actionType))
                {
                    switch (actionType)
                    {
                        case "seenQuest":
                        case "popNews":
                        case "sendTrain":
                        case "acceptTrain":
                        case "welcomeTrain":
                        //case "neighborVisit":
                        case "onValidCityName":
                        case "incrementalExpansionCount":
                        case "expand":
                        case "buildingremodeled":
                        case "citySamHQ":
                        case "sendFranchiseSupply":
                        case "carHarvest":
                        case "isNight":
                        case "unlockCityAtNight":
                        case "dispatchHelicopter":
                        case "supplyMerchantWithinBusStopAoe":
                        case "supplyResortBusiness":
                        case "upgradeHotelGuest":
                        case "acceptHotelVIPStatus":
                        case "grantVIPHotelAccess":
                        case "sawFlashMob":
                        case "placeHeart":
                        case "helpHeart":
                            quest.Progress[index] += 1;
                            break;
                        case "countLights":
                        case "autoHarvest":
                            quest.Progress[index] += amount;
                            break;
                        case "craftCollection":
                            if (taskType == "all" || taskType == itemName)
                            {
                                quest.Progress[index] += 1;
                            }

                            break;
                        case "plantMechanicByClass":
                        case "countNewHelperClicks":
                        case "harvestPlotInWeather": // className is the current weather
                            if (taskType == className)
                            {
                                quest.Progress[index] += amount;
                            }

                            break;
                        case "harvestPlotsInGreenHouse":
                            if (itemName is not null && (taskType == "Plot" || (splitType ?? [taskType]).Contains(itemName)))
                            {
                                quest.Progress[index] += amount;
                            }

                            break;
                        case "harvestByClass":
                        case "startContractByClass":
                        case "placeByClass":
                        case "harvestBusinessByClass":
                        case "clearByClass":
                        case "openBusinessByClass":
                        case "storeItemByClass":
                        case "finishConstructionByClass":
                        case "instantReadyByClass":
                        case "publicVisitorHelpTypeGlobal":
                        case "giveWeatherItem":
                        case "neighborVisit": // This case is special, if type is empty we accept everything, if not we have to check if it matches who we visit
                        {
                            if (className is null)
                                throw new Exception("Can't validate byClass action without className");

                            quest.Progress[index] += CountTaskTypeMatches(taskType, splitType, className, storedObjects, x => x.GetClassName().ToString()) * amount;

                            break;
                        }
                        case "harvestResidenceByName":
                        case "harvestPlotByName":
                        case "openBusinessByName":
                        case "countSupplyItemByName":
                        case "countFarmersMarketOpenings":
                        case "harvestBusinessByName":
                        case "placeBuildingByName":
                        case "sendTourNeighborBusinessByName":
                        case "hotelCheckIn":
                        case "harvestNeighborResidenceByName":
                        case "harvestNeighborPlotByName":
                        case "finishConstructionByName":
                        case "openBusinessByCommodityType":
                        case "transferFromStorageToDisplay":
                        case "travel":
                        case "harvestContractByName":
                        case "harvestItemByName":
                        case "startContractByName":
                        case "moveByName":
                        case "upgradeItemByName":
                        case "acceptTrainByName":
                        case "countStoreItem":
                        case "countMoveToStorage":
                        case "countPlaceFromStorage":
                        case "countStreamPublishByName":
                        {
                            if (itemName is null)
                                throw new Exception("Can't validate byName action without itemName");

                            quest.Progress[index] += CountTaskTypeMatches(taskType, splitType, itemName, storedObjects, x => x.ItemName) * amount;

                            break;
                        }
                        case "harvestResidenceByRegEx":
                        case "harvestNeighborResidenceByRegEx":
                        case "sendTourNeighborBusinessByRegEx":
                        {
                            if (itemName is null)
                                throw new Exception("Can't validate byRegEx action without itemName");

                            quest.Progress[index] += CountWithStoredObjects(Regex.IsMatch(itemName, taskType) ? 1 : 0, storedObjects, x => Regex.IsMatch(x.ItemName, taskType) ? 1 : 0);

                            break;
                        }
                        case "placeByKeyword":
                        case "harvestByKeyword":
                        case "harvestMechanicContractByKeywords":
                        case "harvestMechanicByKeywords":
                        case "harvestBusinessByKeyword":
                        case "openBusinessByKeyword":
                        case "finishConstructionByKeyword":
                        case "storeItemInMechanicUserByKeyword":
                            if (itemName is null)
                                throw new Exception("Can't validate byKeyword action without itemName");

                            if (gameItem is null)
                                throw new Exception("Can't validate byKeyword action without gameItem");

                            quest.Progress[index] += CountWithStoredObjects((splitType ?? [taskType]).Count(gameItem.HasKeyword), storedObjects,
                                x => GameSettingsManager.Instance.GetItem(x.ItemName) is { } storedItem ? (splitType ?? [taskType]).Count(storedItem.HasKeyword) : 0);

                            break;
                        case "storeItemInMechanicUser":
                            if (gameItem?.Type == taskType)
                            {
                                quest.Progress[index] += 1;
                            }

                            break;
                        case "visitorHelp":
                            // plotHarvest, businessSendTour, ...
                            if (task.Type == className)
                                quest.Progress[index] += 1;

                            break;
                        case "deliver":
                            if (task.Type == itemName)
                                quest.Progress[index] += amount;
                            break;
                        case "countNumAtThisStreak":
                            // amount is the object's current streak
                            if (itemName is not null && (splitType ?? [taskType]).Contains(itemName) && amount >= task.Streak)
                            {
                                quest.Progress[index] += 1;
                            }

                            break;
                        case "gainLevels":
                            quest.Progress[index] += amount;
                            break;
                        case "capturePreyByID":
                            // itemName is the prey id, className the prey group
                            if (itemName is null)
                                throw new Exception("Can't validate capturePreyByID action without itemName");

                            if ((taskType == "" || taskType.Equals(itemName) || (splitType is not null && splitType.Contains(itemName))) && (task.GroupId is null || task.GroupId == className))
                                quest.Progress[index] += 1;

                            break;
                    }
                }

                if (actionType == "harvestItemByName" && actionTask == "harvestItemByNameAtNight" && NightModeActive && itemName is not null)
                {
                    quest.Progress[index] += CountTaskTypeMatches(taskType, splitType, itemName, storedObjects, x => x.ItemName);
                }

                if (actionType == "upgradeItemByName" && actionTask == "upgradeItemByRootName" && itemName is not null && (splitType ?? [taskType]).Any(root => GameSettingsManager.Instance.GetOrderedUpgradeChainByRoot(root).Contains(itemName)))
                {
                    quest.Progress[index] += 1;
                }

                if (actionTask == "isLightLevel")
                {
                    quest.Progress[index] = GetComputedLightLevel();
                    continue;
                }

                // Cross-promo games don't exist anymore
                if (actionTask.StartsWith("checkFarmville2Level") || actionTask.StartsWith("checkChefVilleLevel") || actionTask is "checkXpromoGameLevel" or "checkBubbleSafariLevel")
                {
                    quest.Progress[index] = int.Parse(task.Total);
                    continue;
                }

                if (actionTask == "unlockIncentivizedExpansion")
                {
                    if (Worlds.Any(w => w.Type == LastPlayedWorldType && w.HasCompletedIncentivizedExpansion(splitType ?? [taskType])))
                    {
                        quest.Progress[index] = 1;
                    }

                    continue;
                }

                if (actionTask == "gainLevels" && Level >= GameSettingsManager.Instance.GetSettings().HighestLevel)
                {
                    quest.Progress[index] = int.Parse(task.Total);
                    continue;
                }

                // TODO: Clean the old += of gainLevels incrementalExpansionCount and countLights => now use current - start
                if (GetQuestStartKey(actionTask) is { } start)
                {
                    if (quest.GetExtraData(start.Key, start.SubKey) is { } startValue && GetQuestCurrentValue(task) is { } currentValue)
                    {
                        SetStateProgress(quest, index, task, (int)Math.Max(0, currentValue - startValue));
                    }

                    continue;
                }

                // Here we can check global values like counting population or buildings

                if (!IsWorldLoaded() || task.Type is null) continue;

                var resultKey = $"{task.Action}_{taskType}";
                var value = 0;

                switch (actionTask)
                {
                    case "countWorldObjectByName":
                    case "countWorldObjectAndInMallsByName":
                    case "countConstructionOrBuildingByName":
                    {
                        //bus_toyota1_zyngage,bus_toyota1_zyngage_2,bus_toyota1_zyngage_3
                        var names = splitType ?? [taskType];

                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            value = actionTask.Equals("countConstructionOrBuildingByName")
                                ? names.Sum(x => GetWorld().CountConstructionOrBuildingByName(x))
                                : names.Sum(x => GetWorld().CountBuildingByName(x));

                            calculatedResults[resultKey] = value;
                        }

                        quest.Progress[index] = value;

                        continue;
                    }
                    case "countCompletedBuildingByName":
                    {
                        var names = splitType ?? [taskType];

                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            calculatedResults[resultKey] = value = Math.Max(names.Sum(x => GetWorld().CountCompletedBuildingByName(x)), 0);
                        }

                        quest.Progress[index] = value;
                        continue;
                    }
                    case "countWorldObjectByRegEx":
                    {
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountBuildingByRegex(task.Type);

                        quest.Progress[index] = value;
                        continue;
                    }
                    case "countUpgradeItemByRootName":
                    {
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            var roots = splitType ?? [taskType];
                            var descendants = roots
                                .SelectMany(root => GameSettingsManager.Instance.GetOrderedUpgradeChainByRoot(root).Skip(1))
                                .ToList();

                            value = descendants.Count > 0 ? GetWorld().CountBuildingByNames(descendants) : 0;
                            calculatedResults[resultKey] = value;
                        }

                        quest.Progress[index] = value;
                        continue;
                    }
                    case "countPlayerResourceByType":
                        quest.Progress[index] = task.Type switch
                        {
                            "population" => GetWorld().GetCurrentPopulation(),
                            "population,ghost" => GetWorld().GetCurrentPopulation("ghost"),
                            // TODO: Don't use a DTO here, compute the appraisal yield in World
                            "appraisal" => GetWorld().ToAppraisalSummaryDto().Yield,
                            "coin" => Gold,
                            "goods" => Goods,
                            "premium_goods" => PremiumGoods,
                            _ => 0
                        };

                        continue;
                    case "countMonsterPopulation":
                        quest.Progress[index] = GetWorld().GetCurrentPopulation("monster");
                        continue;
                    case "countCollectableByName":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = CountCollectableByName(task.Type);

                        quest.Progress[index] = value;
                        continue;
                    case "isQuestCompleted":
                        quest.Progress[index] = Quests.Count(q => q.Name == task.Type);
                        continue;
                    case "countPlayerMapExpansions":
                        quest.Progress[index] = ExpansionsPurchased;
                        continue;
                    case "countPlayerCropMasteryByType":
                    {
                        var names = splitType ?? [taskType];

                        quest.Progress[index] = names.Max(GetMasteryLevel);
                        continue;
                    }
                    case "countStorageObjectsByType":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = CountStorageItemsByType(task.Type);

                        quest.Progress[index] = value;
                        continue;
                    case "countCrewByItemName":
                    {
                        var names = splitType ?? [taskType];

                        quest.Progress[index] = names.Sum(x => GetWorld().CountCrewMembersByItemName(x));
                        continue;
                    }
                    case "completeCollectionByName":
                    {
                        var names = splitType ?? [taskType];

                        quest.Progress[index] = names.Any(HasCompletedOrTradedInCollection) ? 1 : 0;
                        continue;
                    }
                    case "haveInventoryItems":
                    {
                        var names = splitType ?? [taskType];

                        quest.Progress[index] = names.Sum(CountInventoryItem);
                        continue;
                    }
                    case "checkItemsAtInit":
                        SetStateProgress(quest, index, task, (splitType ?? [taskType]).Sum(CountInventoryItem));
                        continue;
                    case "checkTheme":
                        SetStateProgress(quest, index, task, (splitType ?? [taskType]).Count(GetWorld().ThemeCollections.Contains));
                        continue;
                    case "plantedGardenFlowersByType":
                    case "gardenFlowerCountByType":
                        SetStateProgress(quest, index, task, GetWorld().CountPlantedGardenFlowers(splitType ?? [taskType]));
                        continue;
                    case "isMechanicCrewGateComplete":
                        SetStateProgress(quest, index, task, GetWorld().IsMechanicCrewGateComplete(splitType ?? [taskType], CountInventoryItem("crew_bonus")) ? 1 : 0);
                        continue;
                    case "broadwayGateComplete":
                        SetStateProgress(quest, index, task, CountCompletedBroadwayGates(splitType ?? [taskType], task.Gate?.Split(',') ?? []));
                        continue;
                    case "countVacationFriendHelps":
                        SetStateProgress(quest, index, task, GetWorld().GetMaxTravelersByKeyword(taskType));
                        continue;
                    case "countPlayerResourceCapacityByType":
                        SetStateProgress(quest, index, task, taskType == "energy" ? GetEnergyMax() : 0);
                        continue;
                    case "compareDowntownAppraisalYield":
                        if (GetWorld().Type == WorldType.Downtown)
                        {
                            SetStateProgress(quest, index, task, GetWorld().ToAppraisalSummaryDto().Yield);
                        }

                        continue;
                    case "haveEnergyBonus":
                        quest.Progress[index] = int.TryParse(taskType, out var energyBonus) && GetEnergyModifierTotal() >= energyBonus ? 1 : 0;
                        continue;
                    case "countWorldObjectByKeyword":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountWorldObjectByKeyword(task.Type);

                        quest.Progress[index] = value;
                        continue;
                    case "countSlottedContainerObjects":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            calculatedResults[resultKey] = value = GetWorld().GetMaxStoredObjectsByClass(taskType);
                        }

                        quest.Progress[index] = value;
                        continue;
                    case "checkThemeparkSlots":
                        quest.Progress[index] = GetWorld().GetMaxFilledSlots(splitType ?? [taskType], task.Slots?.Split(',').Select(int.Parse).ToList() ?? []);
                        continue;
                    case "countAnimalsObjects":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountZooAnimals(taskType);
                        
                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;

                        continue;
                    case "checkStreakEffect":
                        if (GetWorld().GetStreakEffectByItemNames(splitType ?? [taskType]) >= task.Streak)
                        {
                            quest.Progress[index] = 1;
                        }
                        continue;
                    case "countFranchiseExpansionsByName":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = CountOpenFranchiseLocations(taskType.Length == 0 ? null : splitType ?? [taskType]);

                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;

                        continue;
                    case "countWorldObjectByClass":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                        {
                            calculatedResults[resultKey] = value = GetWorld().CountBuildingByClassName(taskType);
                        }

                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;

                        continue;
                    case "firstTimeHotelSupply":
                        if (GetWorld().HasOpenHotel())
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    case "resortBusinessThreshold":
                        quest.Progress[index] = GetWorld().GetMaxResortBusinessCount();
                        continue;
                    case "countHeadquarters":
                        if (!calculatedResults.TryGetValue(resultKey, out value))
                            calculatedResults[resultKey] = value = GetWorld().CountBuildingByClassName(taskType);
                        
                        if (value > quest.Progress[index])
                            quest.Progress[index] = value;
                        
                        continue;
                    // TODO: Check how to correctly implement sticky quests
                    case "itemGateComplete":
                        if (HasInventoryGateKeys(taskType, task.Gate ?? "build"))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    case "haveEachCar":
                        if ((splitType ?? [taskType]).All(x => GetCarAmount(x) > 0))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    // TODO: Implement quest extra data
                    case "numberOfCarParts":
                        quest.Progress[index] = Math.Max(quest.Progress[index], (splitType ?? [taskType]).Sum(GetCraftingPartAmount));
                        continue;
                    case "countUniqueWorldObjectsByName":
                    {
                        var groups = taskType.Split('|').Select(group => group.Split(',').Sum(GetWorld().CountBuildingByName) > 0).ToList();

                        quest.Progress[index] = groups[0] ? 3 : groups.Skip(1).Count(owned => owned);
                        continue;
                    }
                    case "countTicketObjectsByType":
                        quest.Progress[index] = Math.Max(quest.Progress[index], Tickets.FirstOrDefault(x => x.Theme == taskType)?.Count ?? 0);
                        continue;
                    case "countOpeningCeremonyPeepsPerLevel":
                        quest.Progress[index] = Math.Max(quest.Progress[index], CountPartyPeepsForLevel("openingCeremony", int.Parse(taskType)));
                        continue;
                    case "countGalaPeepsPerLevel":
                        quest.Progress[index] = Math.Max(quest.Progress[index], CountPartyPeepsForLevel("Gala", int.Parse(taskType)));
                        continue;
                    case "getFlag":
                        quest.Progress[index] = Math.Max(quest.Progress[index], Flags.FirstOrDefault(x => x.Name == taskType)?.Value ?? 0);
                        continue;
                    case "testSeenFlag":
                        if (HasSeenFlag(taskType))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    case "couponObtained":
                        if (HasCoupon(taskType))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    case "getExpansionByCoord":
                    {
                        // x,y[,worldId]
                        var coords = taskType.Split(',');

                        if (coords.Length > 2 && coords[2] != GetWorld().Type.ToDescriptionString()) continue;

                        if (GetWorld().IsPointInTerritory(int.Parse(coords[0]), int.Parse(coords[1])))
                        {
                            quest.Progress[index] = 1;
                        }

                        continue;
                    }
                    case "hasExpansionsByCoords":
                    {
                        var worldId = GetWorld().Type.ToDescriptionString();
                        
                        var owned = taskType.Split('|')
                            .Select(coord => coord.Split(','))
                            .Count(coords => coords.Length > 2 && coords[2] == worldId && GetWorld().IsPointInTerritory(int.Parse(coords[0]), int.Parse(coords[1])));

                        quest.Progress[index] = Math.Max(quest.Progress[index], owned);
                        continue;
                    }
                }
            }
        }
    }

    private static void SetStateProgress(Quest quest, int index, QuestTask task, int value)
    {
        quest.Progress[index] = task.IsSticky() ? Math.Max(quest.Progress[index], value) : value;
    }

    private int CountCompletedBroadwayGates(string[] itemNames, string[] gateNames)
    {
        var building = GetWorld().Objects.LastOrDefault(x => x.StoredInId is null && itemNames.Contains(x.ItemName));

        if (building is null)
        {
            return 0;
        }

        if (building.IsHotel())
        {
            return 3;
        }

        var crewBonus = CountInventoryItem("crew_bonus");

        return gateNames.Count(gate => HasInventoryGateKeys(building.GetItemName(), gate) || building.IsCrewGateComplete(gate, crewBonus));
    }

    // GameQuestUtility::countActionBy*SubHelper
    private static int CountWithStoredObjects(int ownerCount, List<WorldObject>? storedObjects, Func<WorldObject, int> storedCount)
    {
        if (ownerCount > 0 || storedObjects is null)
        {
            return ownerCount;
        }

        return storedObjects.Sum(storedCount);
    }

    private static int CountTaskTypeMatches(string taskType, string[]? splitType, string value, List<WorldObject>? storedObjects, Func<WorldObject, string> storedValue)
    {
        var ownerCount = taskType.Equals(value) || splitType?.Contains(value) == true ? 1 : 0;
        
        return CountWithStoredObjects(ownerCount, storedObjects, x => taskType.Equals(storedValue(x)) || splitType?.Contains(storedValue(x)) == true ? 1 : 0);
    }

    public List<InventoryItem> CheckCompletedQuests()
    {
        var newQuests = new List<Quest>();
        var consumedItems = new List<InventoryItem>();

        foreach (var item in Quests.Where(x => x.QuestType == QuestType.Active))
        {
            if (item.IsCompleted())
            {
                item.QuestType = QuestType.Completed;
                item.ClaimRewards(this);
                consumedItems.AddRange(ConsumeQuestItems(item.Name));

                newQuests.AddRange(item.StartSequels(this));
            }
        }

        Quests.AddRange(newQuests);

        foreach (var quest in newQuests)
        {
            var questItem = QuestSettingsManager.Instance.GetItem(quest.Name);

            if (questItem is not null)
                GrantQuestStartItems(questItem);
        }

        return consumedItems;
    }

    // GameQuest::doQuestCompleteConsumptions
    private List<InventoryItem> ConsumeQuestItems(string questName)
    {
        var consumptions = QuestSettingsManager.Instance.GetItem(questName)?.Consumption?.Items ?? [];
        var removed = new List<InventoryItem>();

        foreach (var consumption in consumptions.Where(x => x.Type == "inventory"))
        {
            var owned = CountInventoryItem(consumption.Name);
            var amount = consumption.Number == "all" ? owned : Math.Min(int.Parse(consumption.Number ?? "0"), owned);

            if (amount <= 0) continue;

            var removedItem = RemoveItem(consumption.Name, amount);

            if (removedItem is not null)
            {
                removed.Add(removedItem);
            }
        }

        return removed;
    }

    // GameQuestUtility::consumeItemsAtInit
    public List<InventoryItem> ConsumeQuestInitItems()
    {
        var removed = new List<InventoryItem>();

        foreach (var quest in Quests.Where(x => x.QuestType == QuestType.Active))
        {
            var tasks = QuestSettingsManager.Instance.GetItem(quest.Name)?.Tasks.Tasks ?? [];

            for (var index = 0; index < tasks.Count; index++)
            {
                var task = tasks[index];

                if (task.Action != "consumeItemsAtInit" || task.Type is null) continue;
                if (quest.Progress[index] + quest.Purchased[index] >= int.Parse(task.Total)) continue;

                foreach (var name in task.Type.Split(','))
                {
                    var owned = CountInventoryItem(name);

                    if (owned <= 0) continue;

                    quest.Progress[index] += owned;

                    var removedItem = RemoveItem(name, owned);

                    if (removedItem is not null)
                    {
                        removed.Add(removedItem);
                    }
                }
            }
        }

        return removed;
    }

    public void SpawnEligibleQuests(Dictionary<string, int> experiments, List<string> ownedItemNames)
    {
        if (IsNew)
        {
            return;
        }

        var worldId = LastPlayedWorldType.ToDescriptionString();
        var population = GetWorld().GetCurrentPopulation();
        var now = ServerUtils.TimeProvider.GetUtcNow();
        var owned = GetOwnedItemNames(ownedItemNames);

        foreach (var item in QuestSettingsManager.Instance.GetAllQuests())
        {
            if (item.SpawnsFrom != "noparent")
            {
                continue;
            }
            
            if (item.Visible != "true" && !QuestSettingsManager.HiddenSpawnableQuests.Contains(item.Name))
            {
                continue;
            }
            
            if (!string.IsNullOrEmpty(item.Validate) && !IsValidatorValid(item.Validate, experiments, owned, now, item.Name))
            {
                continue;
            }
            
            if (!item.IsInExperiments(experiments))
            {
                continue;
            }
            
            if (item.RequiredLevel is not null && Level < item.RequiredLevel)
            {
                continue;
            }
            
            if (item.RequiredPopulation is not null && population < item.RequiredPopulation)
            {
                continue;
            }

            var worlds = string.IsNullOrEmpty(item.Worlds) ? [WorldType.Main.ToDescriptionString()] : item.Worlds.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (!worlds.Contains(worldId))
            {
                continue;
            }

            StartQuest(item);
        }
    }

    // TODO remove this when all quests started
    public void StartMissingSpawnedQuests()
    {
        var completed = Quests.Where(x => x.QuestType == QuestType.Completed).Select(x => x.Name).ToHashSet();

        foreach (var item in QuestSettingsManager.Instance.GetAllQuests())
        {
            if (item.SpawnsFrom is null || !completed.Contains(item.SpawnsFrom))
            {
                continue;
            }

            if (QuestSettingsManager.Instance.GetItem(item.SpawnsFrom)?.Sequels?.Sequels?.Any(x => x.Name == item.Name) == true)
            {
                continue;
            }

            StartQuest(item);
        }
    }

    public bool StartQuest(QuestItem questItem)
    {
        if (Quests.Any(q => q.Name == questItem.Name)) return false;

        Quests.Add(Quest.Create(this, questItem.Name, questItem.Tasks.Tasks.Count, QuestType.Active));
        GrantQuestStartItems(questItem);

        return true;
    }

    public void GrantQuestStartItems(QuestItem questItem)
    {
        var granted = false;

        if (questItem.Init?.Functions is not null)
        {
            foreach (var function in questItem.Init.Functions.Where(f => f.Name == "grantItemOnInit"))
            {
                AddItem(function.ItemName);
                granted = true;
            }
        }

        if (!granted && QuestSettingsManager.QuestStartInventoryItem.TryGetValue(questItem.Name, out var items))
        {
            foreach (var item in items)
                AddItem(item);
        }
    }

    public void ExpireQuest(string questName)
    {
        var quest = Quests.FirstOrDefault(x => x.Name == questName && x.QuestType == QuestType.Active);

        if (quest is null) return;

        quest.QuestType = QuestType.Expired;
    }
}
