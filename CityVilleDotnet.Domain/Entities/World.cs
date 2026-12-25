using System.Text.RegularExpressions;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class World
{
    public int Id { get; set; }
    public string WorldName { get; private set; } = string.Empty;
    public int SizeX { get; private set; }
    public int SizeY { get; private set; }
    public int Population { get; private set; }
    public int PopulationCap { get; private set; }
    public int PopulationMin { get; private set; }
    public int PopulationMax { get; private set; }
    public int PotentialPopulation { get; private set; }
    public int NextBuildingId { get; private set; }
    public List<string> ThemeCollections { get; set; } = [];
    public List<MapRect> MapRects { get; set; } = [];
    public List<WorldObject> Objects { get; set; } = [];
    public List<IncentivizedExpansion> IncentivizedExpansions { get; set; } = [];
    public TrainOrder? TrainOrder { get; private set; }
    public WorldType Type { get; set; } = WorldType.Main;
    public Player? Player { get; set; }
    public string? WorldCreated { get; private set; }
    public string? VisitorCenterMessage { get; private set; }
    public int MacroObjectIdCounter { get; private set; }
    public int LastExpansionTier { get; private set; }
    public List<MacroObject> MacroObjects { get; set; } = [];

    public World()
    {
    }

    public World(string worldName, int sizeX, int sizeY, int population, int populationMin, int populationMax, int populationCap, int potentialPopulation, List<MapRect> mapRects, List<WorldObject> objects, WorldType type = WorldType.Main)
    {
        WorldName = worldName;
        SizeX = sizeX;
        SizeY = sizeY;
        Population = population;
        PopulationCap = populationCap;
        PopulationMin = populationMin;
        PopulationMax = populationMax;
        PotentialPopulation = potentialPopulation;
        MapRects = mapRects;
        Objects = objects;
        Type = type;
        NextBuildingId = objects.Count > 0 ? objects.Max(o => o.WorldFlatId) + 1 : 1;
    }

    public void SetWorldCreated(string? stage)
    {
        WorldCreated = stage;
    }

    public bool IsFtueCompleted()
    {
        return WorldCreated is null;
    }

    public void AddBuilding(WorldObject obj)
    {
        Objects.Add(obj);
    }

    public int GetCurrentPopulation()
    {
        return Population;
    }

    public int GetCurrentPopulation(string populationId)
    {
        return Objects.SelectMany(x => x.GetPopulationYields()).Where(x => x.Population.Id == populationId).Sum(x => x.Yield);
    }

    public int AddBonusPopulation(int amount)
    {
        var remaining = amount;

        foreach (var obj in Objects.Where(x => x.ClassName is BuildingClassType.Residence or BuildingClassType.CustomResidence))
        {
            if (remaining <= 0) break;

            remaining -= obj.AddBonusPopulation(remaining);
        }

        Population += amount - remaining;

        return amount - remaining;
    }

    public string? GetAppraisalId()
    {
        return GameSettingsManager.Instance.GetWorldConfig(Type.ToDescriptionString())?.AppraisalId;
    }

    public bool AreIncentivizedExpansionsEnabled()
    {
        return GameSettingsManager.Instance.GetWorldConfig(Type.ToDescriptionString())?.EnableIncentivizedExpansions ?? true;
    }

    public int AddBonusAppraisal(int amount)
    {
        var appraisalId = GetAppraisalId();

        if (appraisalId is null) return 0;

        var remaining = amount;

        foreach (var obj in Objects.Where(x => x.ClassName != BuildingClassType.ConstructionSite))
        {
            if (remaining <= 0) break;

            remaining -= obj.AddBonusAppraisal(remaining, appraisalId);
        }

        return amount - remaining;
    }

    public void CalculatePopulation()
    {
        var currentPopulation = 0;
        var potentialPopulation = 0;
        var minPopulation = 0;
        var maxPopulation = 0;
        var populationCap = 0;

        foreach (var (population, yield) in Objects.SelectMany(x => x.GetPopulationYields()))
        {
            populationCap += population.Cap ?? 0;
            minPopulation += population.Minimum;
            maxPopulation += population.Maximum;
            currentPopulation += yield;
        }

        PopulationCap = populationCap;
        Population = currentPopulation;
        PopulationMin = minPopulation;
        PopulationMax = maxPopulation;
        PotentialPopulation = potentialPopulation;
    }

    public WorldObject? GetBuildingById(int id)
    {
        return Objects.FirstOrDefault(w => w.WorldFlatId == id);
    }

    public WorldObject GetBuildingByClientId(int id)
    {
        return FindBuildingByClientId(id) ?? throw new DomainException(GameErrorType.ForceReload, $"Can't find building with id {id}");
    }

    private WorldObject? FindBuildingByClientId(int id)
    {
        return Objects.FirstOrDefault(w => w.TempId == id) ?? Objects.FirstOrDefault(w => w.WorldFlatId == id);
    }

    // From GlobalTableOverrideManager, buildings register their tables when the world is loaded
    public List<MechanicItem> GetGlobalTableModifiers()
    {
        return Objects
            .Select(x => GameSettingsManager.Instance.GetItem(x.ItemName))
            .Where(x => x is not null)
            .SelectMany(x => x!.GetGlobalTableModifiers())
            .ToList();
    }

    public int CountBuildingByName(string name)
    {
        return Objects.Count(x => x.ItemName.Equals(name));
    }

    public void StartTrainOrder(string itemName, TrainOperationType operation, string commodityName, long timeSent)
    {
        if (TrainOrder is not null)
            throw new DomainException(GameErrorType.InvalidState);

        TrainOrder = new TrainOrder(itemName, operation, commodityName, timeSent);
    }

    public WorldObject? GetTrainStation()
    {
        return Objects.FirstOrDefault(x => x.ClassName == BuildingClassType.TrainStation);
    }

    public void ClearTrainOrder()
    {
        TrainOrder = null;
    }

    public int CountConstructionOrBuildingByName(string name)
    {
        return Objects.Count(x => x.ItemName.Equals(name) || name.Equals(x.TargetBuildingName));
    }

    public int CountCompletedBuildingByName(string name)
    {
        return Objects.Sum(x => x.ItemName.Equals(name) ? 1 : x.ClassName == BuildingClassType.ConstructionSite && name.Equals(x.TargetBuildingName) ? -1 : 0);
    }

    // From IMysteryCollectionManager::getUpgradeGroupName
    public int GetMysteryCollectionUpgradeGroup(string managerName)
    {
        var headquartersPrefix = managerName switch
        {
            "NationalParkManager" => "mun_national_park_hq_",
            "AlpsVillageManager" => "mun_alps_village_center_",
            "RoseGardenManager" => "mun_rosecastle_",
            "TropicalMansionManager" => "mun_tropical_masion_",
            _ => throw new DomainException(GameErrorType.InvalidData)
        };

        var group = 1;

        for (var level = 1; GameSettingsManager.Instance.GetItem($"{headquartersPrefix}{level}") is not null; level++)
        {
            if (CountBuildingByName($"{headquartersPrefix}{level}") > 0)
            {
                group = level;
            }
        }

        return group;
    }

    public int GetHubLevel(PreyGroupSetting setting)
    {
        return Objects.Where(x => x.StoredInId is null).Select(x => setting.GetHubByName(x.ItemName)?.Level ?? 0).DefaultIfEmpty(0).Max();
    }

    public int CountBuildingByNames(IReadOnlyCollection<string> names)
    {
        return Objects.Count(x => x.StoredInId is null && names.Contains(x.ItemName));
    }

    public int CountCrewMembersByItemName(string itemName)
    {
        return Objects
            .Where(x => x.ItemName.Equals(itemName))
            .Select(x => x.CrewMembers.Count)
            .FirstOrDefault();
    }

    public bool IsMechanicCrewGateComplete(string[] itemNames, int crewBonus)
    {
        var buildings = Objects.Where(x => x.StoredInId is null && x.ItemName == itemNames[0]).ToList();

        return buildings.Count > 0 ? buildings.Any(x => x.IsCrewGateComplete("storage", crewBonus)) : CountBuildingByNames(itemNames) > 0;
    }

    public int CountPlantedGardenFlowers(string[] gardenTypes)
    {
        return Objects
            .Where(x => x.StoredInId is null && x.ClassName == BuildingClassType.Garden && GameSettingsManager.Instance.GetItem(x.ItemName)?.GardenType is { } gardenType && gardenTypes.Contains(gardenType))
            .Sum(x => x.Slots.Count);
    }

    public int CountZooAnimals(string enclosureItemName)
    {
        var enclosure = Objects.FirstOrDefault(x => x.ItemName.Equals(enclosureItemName));

        if (enclosure is null) return 0;

        return enclosure.StorageItems.Sum(x => x.Amount) + enclosure.Slots.Count;
    }

    private static readonly string[] RemodelHeadquartersNames = ["mun_constructioncompany", "mun_constructioncompany_2", "mun_constructioncompany_3"];

    public bool HasRemodelHeadquarters()
    {
        return Objects.Any(x => x.StoredInId is null && RemodelHeadquartersNames.Contains(x.ItemName));
    }
    
    public int CountBuildingByClassName(string className)
    {
        var classType = Enum.Parse<BuildingClassType>(className);
        
        return Objects.Count(x => x.StoredInId is null && x.ClassName.IsA(classType));
    }

    public int CountBuildingByRegex(string pattern)
    {
        var regex = new Regex(pattern);
        return Objects.Count(x => x.StoredInId is null && regex.IsMatch(x.ItemName));
    }

    public int CountWorldObjectByKeyword(string keyword)
    {
        var count = 0;

        foreach (var obj in Objects)
        {
            var item = GameSettingsManager.Instance.GetItem(obj.GetItemName());

            if (item is null) continue;

            if (item.HasKeyword(keyword)) count++;
        }

        return count;
    }

    public int GetAvailableBuildingId()
    {
        return NextBuildingId++;
    }

    // The mun_drawbridge need to be added from the server side since the client never spawn it
    public void AddDrawbridgeSite()
    {
        AddServerConstructionSite("mun_drawbridge", 56, -93);
    }

    public void AddAlpsStationSite()
    {
        AddServerConstructionSite("mun_alps_station_2", 144, 39);
    }

    private void AddServerConstructionSite(string itemName, int x, int y)
    {
        var construction = GameSettingsManager.Instance.GetItem(itemName)?.Construction ?? throw new Exception($"Can't find construction of {itemName}");

        var now = ServerUtils.GetCurrentTime();
        var site = new WorldObject(itemName, BuildingClassType.PeepCapacityResource, null, false, -1, WorldObjectState.Static, 0, now, now, x, y, 0, GetAvailableBuildingId());

        site.SetAsConstructionSite(construction, 0);
        AddBuilding(site);
    }

    public void RemoveBuilding(WorldObject obj)
    {
        if (Objects.Any(x => x.StoredInId == obj.WorldFlatId))
        {
            throw new Exception($"Can't remove {obj.ItemName} ({obj.WorldFlatId}), it still stores buildings");
        }

        Objects.Remove(obj);
    }

    public List<WorldObject> Explode(WorldObject owner, WorldRectItem worldRect, IReadOnlyDictionary<string, int> tempIds)
    {
        var children = new List<WorldObject>();

        foreach (var rectObj in worldRect.Objects.Objects)
        {
            var childItem = GameSettingsManager.Instance.GetItem(rectObj.ItemName);

            if (childItem is null) continue;

            var childObj = WorldObject.CreateFromWorldRect(
                rectObj,
                childItem.GetBuildingClassType(),
                tempIds.GetValueOrDefault(rectObj.Id, -1),
                owner.X + rectObj.X,
                owner.Y + rectObj.Y,
                owner.Z ?? 0,
                GetAvailableBuildingId()
            );

            if (rectObj.UseConstructionSite == "true" && childItem.Construction is not null)
            {
                var csItem = GameSettingsManager.Instance.GetItem(childItem.Construction);

                if (csItem is not null)
                    childObj.SetAsConstructionSite(childItem.Construction, csItem.NumberOfStages ?? 0);
            }

            AddBuilding(childObj);
            children.Add(childObj);
        }

        RemoveBuilding(owner);

        return children;
    }

    public void CreateMacroObject(string macroPrefix, string parentItemName, List<WorldObject> children)
    {
        var macroObject = new MacroObject($"{macroPrefix}_{MacroObjectIdCounter++}", parentItemName);

        foreach (var child in children)
        {
            child.AttachToMacroObject(macroObject.Name);
        }

        MacroObjects.Add(macroObject);
    }

    public MacroObject? GetMacroObjectByName(string name)
    {
        return MacroObjects.FirstOrDefault(x => x.Name == name);
    }

    public List<WorldObject> GetMacroObjectChildren(MacroObject macroObject)
    {
        return Objects.Where(x => x.ParentMacroObjectId == macroObject.Name).ToList();
    }

    public void UpgradeMacroObject(WorldObject owner, string upgradeMacroItemName)
    {
        var macroObject = GetMacroObjectByName(owner.ParentMacroObjectId ?? string.Empty) ?? throw new Exception($"No macro object found for {owner.ItemName}");

        macroObject.Upgrade(upgradeMacroItemName);

        foreach (var truck in GetMacroObjectChildren(macroObject).Where(x => x.ClassName == BuildingClassType.Truck))
        {
            truck.UnlockTruck(owner);
        }
    }

    public void RemoveMacroObject(MacroObject macroObject, List<WorldObject> children)
    {
        foreach (var child in children)
        {
            RemoveBuilding(child);
        }

        MacroObjects.Remove(macroObject);
    }

    public WorldObject EmbedDynamicExpansionObject(DynamicExpansionObjectItem definition, int baseX, int baseY, int tempId)
    {
        var item = GameSettingsManager.Instance.GetItem(definition.ItemName);

        if (item is null) throw new Exception($"Can't find item {definition.ItemName}");

        var obj = new WorldObject(
            definition.ItemName,
            item.GetBuildingClassType(),
            null,
            false,
            tempId,
            WorldObjectState.Static,
            definition.Direction,
            ServerUtils.GetCurrentTime(),
            ServerUtils.GetCurrentTime(),
            baseX + definition.XOffset,
            baseY + definition.YOffset,
            0,
            GetAvailableBuildingId()
        );

        if (definition.IsConstruction() && item.Construction is not null)
        {
            var constructionItem = GameSettingsManager.Instance.GetItem(item.Construction);

            if (constructionItem?.NumberOfStages is null)
                throw new Exception($"Construction item not found with {item.Construction}");

            obj.SetAsConstructionSite(item.Construction, constructionItem.NumberOfStages.Value);
        }

        AddBuilding(obj);

        return obj;
    }

    public IncentivizedExpansion GetOrCreateIncentivizedExpansion(string expansionId)
    {
        var expansion = IncentivizedExpansions.FirstOrDefault(x => x.ExpansionId == expansionId);

        if (expansion is null)
        {
            expansion = new IncentivizedExpansion(expansionId);
            IncentivizedExpansions.Add(expansion);
        }

        return expansion;
    }

    public bool HasCompletedIncentivizedExpansion(string[] expansionIds)
    {
        return IncentivizedExpansions.Any(x => x.IsCompleted && expansionIds.Contains(x.ExpansionId));
    }

    public void SetLastExpansionTier(int tier)
    {
        LastExpansionTier = tier;
    }

    public void AddMapRect(MapRect mapRect)
    {
        // FIXME: Check if this map already exist
        MapRects.Add(mapRect);
    }

    public bool IsPointInTerritory(int x, int y)
    {
        return MapRects.Any(r => x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height);
    }

    public void GrantFreeExpansions(string? expansionCoords, string? expansionType)
    {
        if (string.IsNullOrEmpty(expansionCoords) || string.IsNullOrEmpty(expansionType)) return;

        var expansionItem = GameSettingsManager.Instance.GetItem(expansionType);

        if (expansionItem?.Width is null || expansionItem.Height is null) return;

        var width = expansionItem.Width.Value;
        var height = expansionItem.Height.Value;

        // coordinates are a flat list of x|y pairs, "-12|-36" (see client ExpansionManager.onProcessGrantedExpansionsFromMapResource)
        var coords = expansionCoords.Split('|');

        for (var i = 0; i + 1 < coords.Length; i += 2)
        {
            if (!int.TryParse(coords[i], out var x) || !int.TryParse(coords[i + 1], out var y)) continue;

            var intersectsTerritory = MapRects.Any(r => x < r.X + r.Width && r.X < x + width && y < r.Y + r.Height && r.Y < y + height);

            if (intersectsTerritory) continue;

            MapRects.Add(new MapRect
            {
                X = x,
                Y = y,
                Width = width,
                Height = height
            });
        }
    }

    public string SetWorldName(string name)
    {
        var newName = name.Trim();

        if (newName.Length > 32)
        {
            newName = newName[..32].TrimEnd();
        }

        WorldName = newName;

        return newName;
    }

    public void SetVisitorCenterMessage(string message)
    {
        VisitorCenterMessage = message;
    }

    public void ReplaceBuildingFromLotOrder(LotOrder lotOrder)
    {
        var building = Objects.FirstOrDefault(x => x.WorldFlatId == lotOrder.LotId);

        if (building is null) return;
        if (building.ClassName != BuildingClassType.LotSite) throw new Exception("Building is not a LotSite");

        var gameItem = GameSettingsManager.Instance.GetItem(lotOrder.ResourceType);

        if (gameItem is null) throw new Exception("Item not found");

        building.ItemName = lotOrder.ResourceType;
        building.ClassName = gameItem.GetBuildingClassType();
        building.Close();
    }

    public void CleanTempIDs()
    {
        // Avoid IDs conflict after refresh
        foreach (var obj in Objects.Where(o => o.TempId != -1))
        {
            obj.CleanTempId();
        }
    }

    public void UpdateTheme(string theme, bool enable)
    {
        if (enable)
        {
            ThemeCollections.Add(theme);
        }
        else
        {
            ThemeCollections.Remove(theme);
        }
    }

    // GameQuestUtility::checkStreakEffect
    public int GetStreakEffectByItemNames(string[] itemNames)
    {
        return Objects.FirstOrDefault(o => itemNames.Contains(o.ItemName))?.EnergyModifier ?? 0;
    }
}