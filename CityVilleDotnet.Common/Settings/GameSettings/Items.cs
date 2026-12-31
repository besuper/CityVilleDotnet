using System.Globalization;
using System.Xml.Serialization;
using CityVilleDotnet.Common.Settings.QuestSettings;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
public class ItemsContainer
{
    [XmlElement("item")] public required List<GameItem?> Items { get; set; }
}

[Serializable]
public class GameItem
{
    private readonly Dictionary<string, GameItem> _mechanicPackItems = [];

    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("derivesFrom")] public string? DerivesFrom { get; set; }
    [XmlAttribute("doNotInherit")] public string? DoNotInherit { get; set; }
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlAttribute("className")] public string? ClassName { get; set; }
    [XmlAttribute("subLicenseID")] public int SubLicenseId { get; set; }
    [XmlAttribute("initialState")] public string? InitialState { get; set; }
    [XmlAttribute("behavior")] public string? Behavior { get; set; }
    [XmlAttribute("sellSendsToInventory")] public string? SellSendsToInventory { get; set; }
    [XmlIgnore] public bool IsSellSendsToInventory => SellSendsToInventory == "true";
    [XmlAttribute("interactOnLock")] public string? InteractOnLockString { get; set; }
    [XmlIgnore] public bool InteractOnLock => InteractOnLockString == "true";
    [XmlAttribute("allowWither")] public string? AllowWitherString { get; set; }
    [XmlIgnore] public bool AllowWither => AllowWitherString != "false";
    [XmlAttribute("storable")] public string? StorableString { get; set; }
    [XmlAttribute("giftable")] public string? GiftableString { get; set; }
    [XmlAttribute("lootable")] public string? LootableString { get; set; }
    [XmlIgnore] public bool Storable => StorableString != "false";
    [XmlIgnore] public int? Height { get; set; }

    [XmlAttribute("height")]
    public string? HeightString
    {
        get => Height?.ToString();
        set => Height = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlIgnore] public int? Width { get; set; }

    [XmlAttribute("width")]
    public string? WidthString
    {
        get => Width?.ToString();
        set => Width = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlElement("requiredLevel")]
    public string? RequiredLevelString
    {
        get => RequiredLevel?.ToString();
        set => RequiredLevel = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? RequiredLevel { get; set; }

    [XmlElement("requiredPopulation")] public int? RequiredPopulation { get; set; }
    [XmlElement("headquarters")] public string? HeadquartersName { get; set; }

    [XmlElement("centerPart")] public string? BridgeCenterPart { get; set; }
    [XmlElement("rightPart")] public string? BridgeRightPart { get; set; }

    [XmlElement("grantedExpansionType")] public string? GrantedExpansionType { get; set; }
    [XmlElement("grantedExpansionsOnPlace")] public string? GrantedExpansionsOnPlace { get; set; }
    [XmlElement("grantedExpansionsOnFinish")] public string? GrantedExpansionsOnFinish { get; set; }

    [XmlAttribute("multipop")] public string? MultipopString { get; set; }
    [XmlIgnore] public bool IsMultipop => MultipopString == "true";
    [XmlElement("population")] public List<PopulationItem> Populations { get; set; } = [];
    [XmlIgnore] public PopulationItem? Population => Populations.FirstOrDefault();
    [XmlElement("appraisal")] public List<AppraisalDefinitionItem> Appraisals { get; set; } = [];
    [XmlElement("upgrade")] public UpgradeItem? Upgrade { get; set; }
    [XmlElement("level")] public int? Level { get; set; }

    [XmlElement("cost")] public ItemCost? CostSetting { get; set; }
    [XmlIgnore] public int? Cost => CostSetting?.Value;
    [XmlElement("trackCountInFeatureData")] public bool TrackCountInFeatureData { get; set; }
    [XmlElement("isDummyObject")] public bool IsDummyObject { get; set; }
    [XmlElement("endDate")] public string? EndDate { get; set; }
    [XmlElement("unlock")] public string? Unlock { get; set; }

    // Support empty tag <unlockCost/>
    [XmlElement("unlockCost")]
    public string? UnlockCostString
    {
        get => UnlockCost?.ToString();
        set => UnlockCost = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? UnlockCost { get; set; }

    [XmlElement("cash")]
    public string? CashString
    {
        get => Cash?.ToString();
        set => Cash = double.TryParse(value, CultureInfo.InvariantCulture, out var cash) ? (int)cash : 0;
    }

    [XmlIgnore] public int? Cash { get; set; }

    [XmlArray("regenerableRewards"), XmlArrayItem("reward")] public List<RegenerableRewardItem> RegenerableRewards { get; set; } = [];

    [XmlElement("growTime")] public double? GrowTime { get; set; }

    [XmlElement("coinYield")] public int? CoinYield { get; set; }

    [XmlElement("cashYield")] public int? CashYield { get; set; }

    [XmlElement("xpYield")] public int? XpYield { get; set; }
    [XmlElement("timedType")] public string? TimedType { get; set; }
    [XmlElement("secondsActive")] public int? SecondsActive { get; set; }
    [XmlElement("energyRegeneration")] public int? EnergyRegeneration { get; set; }

    [XmlElement("goodsReward")] public int? GoodsReward { get; set; }

    [XmlElement("goods")] public int? Goods { get; set; }

    [XmlElement("trainTripTime")] public int? TrainTripTime { get; set; }

    [XmlElement("trainSpeedUpCost")] public int? TrainSpeedUpCost { get; set; }

    [XmlElement("trainPayout")] public TieredValueReference? TrainPayout { get; set; }

    [XmlElement("trainTouristPayout")] public TieredValueReference? TrainTourist { get; set; }

    [XmlElement("construction")] public string? Construction { get; set; }

    [XmlElement("commodityReq")] public int? CommodityRequired { get; set; }
    [XmlElement("customerCapacity")] public int? CustomerCapacity { get; set; }
    [XmlElement("guestFillCost")] public int? GuestFillCost { get; set; }
    [XmlElement("maxFloors")] public int? MaxFloors { get; set; }
    [XmlArray("floors"), XmlArrayItem("floor")] public List<HotelFloorItem> HotelFloors { get; set; } = [];
    [XmlElement("numberOfStages")] public int? NumberOfStages { get; set; }
    [XmlElement("energyCostPerBuild")] public int? EnergyCostPerBuild { get; set; }
    [XmlElement("energyRewards")] public int? EnergyRewards { get; set; }
    [XmlElement("coinRewards")] public int? CoinRewards { get; set; }
    [XmlArray("itemRewards"), XmlArrayItem("itemName")] public List<ItemRewardItem> ItemRewards { get; set; } = [];
    [XmlElement("harvestMultiplier")] public int? HarvestMultiplier { get; set; }
    [XmlElement("useHarvestMultForCost")] public bool UseHarvestMultForCost { get; set; }
    [XmlElement("useMultiplierForContract")] public bool UseMultiplierForContract { get; set; }
    [XmlElement("commodity")] public required List<CommodityItem> Commodity { get; set; }
    [XmlElement("randomModifiers")] public List<RandomModifiers> RandomModifiersList { get; set; } = [];
    [XmlElement("randomModifierGroups")] public RandomModifierGroupsContainer? RandomModifierGroups { get; set; }
    [XmlElement("energyCost")] public EnergyCost? EnergyCost { get; set; }
    [XmlArray("energyModifier"), XmlArrayItem("slotsFilled")] public List<EnergySlotsFilled> EnergyModifier { get; set; } = [];
    [XmlElement("mechanics")] public MechanicsContainer? Mechanics { get; set; }
    [XmlAttribute("mechanicPack")] public string? MechanicPack { get; set; }
    [XmlElement("mechanicPacks")] public MechanicPacksContainer? MechanicPacks { get; set; }
    [XmlElement("gates")] public required GatesContainer? Gates { get; set; }
    [XmlElement("sizeX")] public int? SizeX { get; set; }
    [XmlElement("sizeY")] public int? SizeY { get; set; }
    [XmlElement("busStopAoeRadius")] public double BusStopAoeRadius { get; set; }
    [XmlElement("shockwave")] public ShockwaveItem? Shockwave { get; set; }
    [XmlElement("berthsquares")] public string? BerthSquares { get; set; }
    [XmlElement("supportedShipKeywords")] public string? SupportedShipKeywords { get; set; }
    [XmlElement("image")] public List<ImageItem> Images { get; set; } = [];
    [XmlElement("anyData")] public List<AnyDataItem> AnyData { get; set; } = [];
    [XmlElement("contractPlaceableOn")] public string? ContractPlaceableOn { get; set; }
    [XmlElement("energy")] public int? Energy { get; set; }
    [XmlElement("numFriendHelpers")] public int NumFriendHelpers { get; set; }
    [XmlElement("travelerCost")] public int TravelerCost { get; set; }
    [XmlElement("helicopterType")] public string? HelicopterType { get; set; }
    [XmlElement("helicopterBldgCount")] public int? HelicopterBuildingCount { get; set; }
    [XmlElement("inventoryItemCost")] public InventoryItemCostItem? InventoryItemCost { get; set; }
    [XmlElement("instantReadyCost")] public int InstantReadyCost { get; set; }

    public double GetAnyDataDouble(string key, double defaultValue)
    {
        var value = AnyData.FirstOrDefault(x => x.Key == key)?.Value;

        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) ? result : defaultValue;
    }
    [XmlElement("bridgeparts")] public BridgePartsContainer? BridgeParts { get; set; }
    [XmlElement("themeParkStorage")] public ThemeParkStorageContainer? ThemeParkStorage { get; set; }
    [XmlElement("keyword")] public List<string> Keywords { get; set; } = [];
    [XmlElement("mastery")] public required List<MasteryItem> MasteryItems { get; set; }
    [XmlElement("storageUnit")] public StorageUnitItem? StorageUnit { get; set; }
    [XmlElement("validate")] public List<ValidateItem> Validations { get; set; } = [];
    [XmlElement("inventoryChecks")] public InventoryChecksContainer? InventoryChecks { get; set; }
    [XmlElement("inventoryLimit")] public int InventoryLimit { get; set; }
    [XmlElement("tier")] public string? Tier { get; set; }
    [XmlElement("signatures")] public bool? Signatures { get; set; }
    [XmlElement("positiveStreak")] public string? PositiveStreak { get; set; }
    [XmlElement("negativeStreak")] public string? NegativeStreak { get; set; }
    [XmlElement("positiveStreakMaxEffect")] public int PositiveStreakMaxEffect { get; set; }
    [XmlElement("startingStreakValue")] public int StartingStreakValue { get; set; }
    [XmlElement("sunsetQuest")] public string? SunsetQuest { get; set; }
    [XmlElement("remodelXp")] public int? RemodelXp { get; set; }
    [XmlElement("remodels")] public RemodelsContainer? Remodels { get; set; }
    [XmlElement("rarity")] public string? Rarity { get; set; }
    [XmlElement("unlocksItem")] public string? UnlocksItem { get; set; }
    [XmlElement("workers")] public WorkersDefinitionItem? Workers { get; set; }
    [XmlElement("harvestBonuses")] public HarvestBonusesContainer? HarvestBonuses { get; set; }
    [XmlElement("harvestMechanicData")] public HarvestMechanicDataItem? HarvestMechanicData { get; set; }
    [XmlElement("harvestLoopConfig")] public HarvestLoopConfigItem? HarvestLoopConfig { get; set; }
    [XmlElement("corporationType")] public string? CorporationType { get; set; }
    [XmlElement("corporationLevel")] public int CorporationLevel { get; set; }
    [XmlElement("gardenType")] public string? GardenType { get; set; }
    [XmlElement("partyType")] public string? PartyType { get; set; }
    [XmlElement("partyLevel")] public int PartyLevel { get; set; }
    [XmlElement("peepType")] public string? PeepType { get; set; }
    [XmlArray("Genres"), XmlArrayItem("genre")] public List<PartyGenreItem> PartyGenres { get; set; } = [];
    [XmlArray("rewardsGenre"), XmlArrayItem("genre")] public List<PartyGenreRewardsItem> PartyGenreRewards { get; set; } = [];
    [XmlArray("upgradeRewards"), XmlArrayItem("reward")] public List<PartyRewardItem> PartyUpgradeRewards { get; set; } = [];
    [XmlIgnore] public int? NumCrop { get; set; }

    [XmlElement("numCrop")]
    public string? NumCropString
    {
        get => NumCrop?.ToString();
        set => NumCrop = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    public bool HasKeyword(string keyword)
    {
        return Keywords.Contains(keyword);
    }

    // GameQuestUtility::countActionByClassTypeSubHelper
    public int GetContractQuestMultiplier()
    {
        return UseMultiplierForContract && HarvestMultiplier > 0 ? 1 + HarvestMultiplier.Value / 100 : 1;
    }

    // Item::parsePointVector: "x|y;x|y", a trailing ';' adds the point (0, 0)
    public List<(int X, int Y)> GetBerthSquares()
    {
        if (string.IsNullOrEmpty(BerthSquares)) return [];

        return BerthSquares.Split(';')
            .Select(x => x.Split('|'))
            .Select(x => (ParseCoordinate(x.ElementAtOrDefault(0)), ParseCoordinate(x.ElementAtOrDefault(1))))
            .ToList();
    }

    private static int ParseCoordinate(string? value)
    {
        return int.TryParse(value, out var coordinate) ? coordinate : 0;
    }

    public bool SupportsShip(GameItem ship)
    {
        if (string.IsNullOrEmpty(SupportedShipKeywords)) return true;

        return SupportedShipKeywords.Split(',').Any(ship.HasKeyword);
    }

    public int[] GetPositiveStreakRewards()
    {
        return ParseStreakRewards(PositiveStreak);
    }

    public int[] GetNegativeStreakRewards()
    {
        return ParseStreakRewards(NegativeStreak);
    }

    public int GetStreakMaxEffect()
    {
        return StartingStreakValue > 0 ? StartingStreakValue : PositiveStreakMaxEffect;
    }

    // From InventoryCheckManager::onItemAdd, the item is stored in featureData[featureDataKey] instead of the inventory
    public string? GetAddFeatureDataKey()
    {
        return InventoryChecks?.Checks.FirstOrDefault(x => x is { Type: "add", Callback: "onItemAdd" })?.Params?.FeatureDataKey;
    }

    // InventoryCheckManager::onRegenerableResourceAdd
    public InventoryCheckParams? GetRegenerableResourceAddParams()
    {
        return InventoryChecks?.Checks.FirstOrDefault(x => x is { Type: "add", Callback: "onRegenerableResourceAdd" })?.Params;
    }

    // InventoryCheckManager::onTicketAdd
    public InventoryCheckParams? GetTicketAddParams()
    {
        return InventoryChecks?.Checks.FirstOrDefault(x => x is { Type: "add", Callback: "onTicketAdd" })?.Params;
    }

    public bool HasMysteryCollectibleAddCheck()
    {
        return InventoryChecks?.Checks.Any(x => x is { Type: "add", Callback: "onMysteryCollectibleAdd" }) ?? false;
    }

    public int? GetCapacitySetQuantity()
    {
        return InventoryChecks?.Checks.FirstOrDefault(x => x is { Type: "add", Callback: "onCapacitySet" })?.Params?.Quantity;
    }

    // From Item::carTier
    public int GetCarTier()
    {
        return int.TryParse(Tier, out var tier) ? tier : 1;
    }

    private static int[] ParseStreakRewards(string? rewards)
    {
        if (string.IsNullOrEmpty(rewards)) return [];

        return rewards.Split(',').Select(int.Parse).ToArray();
    }

    public List<GatesItem> GetGates()
    {
        return Gates?.Gates ?? [];
    }

    public GatesItem? GetStatusGate(string gateName)
    {
        return GetGates().FirstOrDefault(x => x.Name == gateName && x.Type == "status");
    }

    public GatesItem? GetMechanicGate(string data)
    {
        return GetGates().FirstOrDefault(x => x.Type == "mechanic" && x.Data == data);
    }

    // Composite gates only reference their sub gates by name (CompositeGate::takeKeys)
    public List<GateKey> GetInventoryGateKeys(string gateName)
    {
        var gate = GetGates().FirstOrDefault(x => x.Name == gateName);

        if (gate is null) return [];

        var keys = gate.Keys.Where(x => x is not null).Select(x => x!);

        if (gate.Type == "composite")
            return keys.SelectMany(x => GetInventoryGateKeys(x.Name)).ToList();

        // if null => inventory by default
        if (!string.IsNullOrEmpty(gate.Type) && gate.Type is not ("inventory" or "upgrade_inventory" or "crinventory")) return [];

        return keys.ToList();
    }

    // InventoryGate::addGlobalTable
    public List<QuestOverrideTable> GetGateOverrideTables(string gateName)
    {
        var gate = GetGates().FirstOrDefault(x => x.Name == gateName);

        if (gate is null)
        {
            return [];
        }

        var keys = gate.Keys.OfType<GateKey>();

        if (gate.Type is "composite" or "composite_recipe")
        {
            return keys.SelectMany(x => GetGateOverrideTables(x.Name)).ToList();
        }

        if (!string.IsNullOrEmpty(gate.Type) && gate.Type is not ("inventory" or "upgrade_inventory" or "recipe_gate" or "mechanic_inventory" or "crinventory"))
        {
            return [];
        }

        return keys.Where(x => x.Viral == "grindable").SelectMany(x => x.OverrideTables).ToList();
    }

    public RemodelDefinitionItem? GetRemodelDefinitionByName(string itemName)
    {
        return Remodels?.Definitions.FirstOrDefault(x => x.Item == itemName);
    }

    public bool IsExpired(DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(EndDate)) return false;

        var parts = EndDate.Trim().Split(' ');
        var localDate = DateTime.ParseExact($"{parts[0]} {parts[1]}", "M/d/yyyy H:mm:ss", CultureInfo.InvariantCulture);
        var utcOffset = parts.Length > 2 && parts[2] == "PST" ? -8 : -7;

        return localDate.AddHours(-utcOffset) <= utcNow;
    }

    public int GetSellPrice()
    {
        var settings = GameSettingsManager.Instance.GetSettings();

        if (Goods > 0)
            return (int)Math.Ceiling(Goods.Value * (1 / settings.GoodsToCoinRatio) * settings.SellBackRatio);

        return (int)Math.Ceiling((Cost ?? 0) * settings.SellBackRatio);
    }

    public bool HasDiscountedGrowTime()
    {
        return !Name.Contains("contract_santasleigh") && !Name.Contains("contract_space");
    }

    public bool HasMasteries()
    {
        return MasteryItems.Count > 0;
    }

    public HotelFloorItem? GetHotelFloor(int floorId)
    {
        return floorId >= 0 && floorId <= (MaxFloors ?? 0) ? HotelFloors.ElementAtOrDefault(floorId) : null;
    }

    public int GetDefaultHotelFloorId()
    {
        return HotelFloors.LastOrDefault(x => x.UpgradeCost == 0 && x.UpgradeCash == 0)?.Id ?? 1;
    }

    public int GetHotelCustomersReq()
    {
        return CustomerCapacity ?? CommodityRequired ?? 0;
    }

    public MechanicItem? GetObjectStorageMechanic()
    {
        return StorageUnit is null || ThemeParkStorage is not null ? null : Mechanics?.GetMechanicByGameMode("GMMechanicStore")?.GetMechanicItemByType("slots");
    }

    public ValidateItem? GetValidation(string name)
    {
        return Validations.FirstOrDefault(x => x.Name == name);
    }

    // Item::getAvailableMechanicPackData
    public string? GetMechanicPackName(Func<ValidateFunc, bool> isFuncValid)
    {
        var packs = MechanicPacks?.Packs ?? [];
        var defaultPack = packs.FirstOrDefault(x => x.IsDefault);

        if (defaultPack?.Validator is not null && IsMechanicPackValid(defaultPack.Validator, isFuncValid))
        {
            return defaultPack.Name;
        }

        return packs.FirstOrDefault(x => !x.IsDefault && (x.Validator is null || IsMechanicPackValid(x.Validator, isFuncValid)))?.Name;
    }

    private bool IsMechanicPackValid(string validatorName, Func<ValidateFunc, bool> isFuncValid)
    {
        var validation = GetValidation(validatorName) ?? GameSettingsManager.Instance.GetValidator(validatorName);

        return validation?.IsValid(isFuncValid) == true;
    }

    public GameItem WithMechanicPack(string? packName)
    {
        return packName is not null && _mechanicPackItems.TryGetValue(packName, out var item) ? item : this;
    }

    // GameSettings::loadAndReplaceMechanicPackXmlIntoItem
    internal void BuildMechanicPackItems(IReadOnlyDictionary<string, MechanicsContainer?> mechanicPacks)
    {
        foreach (var pack in MechanicPacks?.Packs ?? [])
        {
            if (pack.Name is null || !mechanicPacks.TryGetValue(pack.Name, out var packMechanics)) continue;

            var item = (GameItem)MemberwiseClone();
            item.Mechanics = GameItemInheritance.MergeMechanics(Mechanics?.GetNonRemovable(), packMechanics);

            _mechanicPackItems[pack.Name] = item;
        }
    }

    public MechanicItem? GetGameEventMechanic(string type)
    {
        if (Mechanics?.GameEventMechanics is null) return null;

        foreach (var gem in Mechanics.GameEventMechanics)
        {
            var mechanic = gem.GetMechanicItemByType(type);

            if (mechanic is not null) return mechanic;
        }

        return null;
    }

    // From GlobalTableModifierMechanic, the "load" game mode is the state rebuilt every time the world is loaded
    public List<MechanicItem> GetGlobalTableModifiers()
    {
        if (Mechanics?.GameEventMechanics is null) return [];

        return Mechanics.GameEventMechanics
            .Where(x => x.GameMode == "load")
            .SelectMany(x => x.Mechanics ?? [])
            .Where(x => x.ClassName == "GlobalTableModifierMechanic" && x.Action == "add" && x.TargetKeyword is not null && x.Table is not null && !GameSettingsManager.UnsupportedGlobalTables.Contains(x.Table))
            .ToList();
    }

    // From AddToWorldMechanic, the factoryClass static callback is called when the item is placed
    public IEnumerable<MechanicItem> GetAddToWorldCallbacks()
    {
        return Mechanics?.GetMechanicByGameMode("onAddToWorld")?.Mechanics?
            .Where(x => x is { ClassName: "AddToWorldMechanic", FactoryClass: not null, Callback: not null }) ?? [];
    }

    public string? GetSupplyStateMechanicClass()
    {
        return GetGameEventMechanic("supplyState")?.ClassName;
    }

    public bool IsOpenSupplyState()
    {
        return GetSupplyStateMechanicClass() == "BaseOpenMechanic";
    }

    // BaseOpenMechanic::duration
    public int GetOpenDuration()
    {
        var duration = (int)(GetGameEventMechanic("supplyState")?.Duration ?? 0);

        return duration > 0 ? duration : HarvestLoopConfig?.TimerDuration ?? 0;
    }

    public bool TracksCustomerSources()
    {
        return Mechanics?.GetMechanicByGameMode("NPCEnterAction")?.GetMechanicItemByType("harvestState")?.TrackCustomerSources == true;
    }

    public bool IsCustomerSupplyState()
    {
        return GetSupplyStateMechanicClass() == "CustomerSupplyMechanic";
    }

    public bool IsTimedSupplyState()
    {
        return GetSupplyStateMechanicClass() == "SupplyMechanic";
    }

    public bool IsStorageSupply()
    {
        return GetGameEventMechanic("supply")?.ClassName == "StorageSupplyMechanic";
    }

    public bool IsThemeParkSupply()
    {
        return GetGameEventMechanic("supply")?.ClassName == "ThemeParkSupplyMechanic";
    }

    public GameItem GetFirstDeriveItem(GameItem item)
    {
        if (item.DerivesFrom is not null)
        {
            var parentItem = GameSettingsManager.Instance.GetItem(item.DerivesFrom);

            if (parentItem is null) return item;

            return GetFirstDeriveItem(parentItem);
        }

        return item;
    }

    public string? GetDefaultCommodityName()
    {
        if (Commodity.Count > 1)
            return Commodity.FirstOrDefault(x => x.Default > 0)?.Name;

        return Commodity.FirstOrDefault()?.Name;
    }

    public IEnumerable<PopulationItem> GetPopulations()
    {
        return IsMultipop ? Populations : Populations.Take(1);
    }

    public int? GetPopulationAddQuantity()
    {
        var check = InventoryChecks?.Checks.FirstOrDefault(x => x.Params?.IsPopulationItem == true && x.Type == "add");

        return check?.Params?.Quantity;
    }

    public AppraisalDefinitionItem? GetAppraisal(string appraisalId)
    {
        return Appraisals.FirstOrDefault(x => x.Id == appraisalId);
    }

    public int GetMaxWorkers()
    {
        return Workers?.GetMaxWorkers() ?? 0;
    }

    public HarvestBonusItem? GetWorkerHarvestBonus()
    {
        return HarvestBonuses?.Bonuses.FirstOrDefault(x => x.Name == "workerBonus");
    }

    public bool CanYieldPopulationItems()
    {
        foreach (var randomModifiers in RandomModifiersList)
        {
            foreach (var modifier in randomModifiers.Modifiers ?? [])
            {
                var table = GameSettingsManager.Instance.GetRandomModifier(modifier.TableName);

                if (table is null) continue;

                foreach (var roll in table.Rolls)
                {
                    if (!roll.Rewards.TryGetValue("item", out var elements)) continue;

                    if (elements.Any(x => GameSettingsManager.Instance.GetItem(x.Name)?.GetPopulationAddQuantity() is not null))
                        return true;
                }
            }
        }

        return false;
    }
}

[Serializable]
public class ItemCost
{
    [XmlText] public int Value { get; set; }
    [XmlAttribute("itemFieldModifier")] public string? Modifier { get; set; }
    [XmlAttribute("itemFieldMultiplier")] public int Multiplier { get; set; } = 1;

    [XmlIgnore] public bool ScalesWithItemCount => Modifier == "getCostPricingByItemCount";

    public int GetCost(int ownedCount)
    {
        return ScalesWithItemCount ? Value + Value * Multiplier * ownedCount : Value;
    }
}

[Serializable]
public class InventoryChecksContainer
{
    [XmlElement("inventoryCheck")] public required List<InventoryCheckItem> Checks { get; set; }
}

[Serializable]
public class InventoryCheckItem
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlAttribute("callback")] public string? Callback { get; set; }
    [XmlElement("params")] public InventoryCheckParams? Params { get; set; }
}

[Serializable]
public class InventoryCheckParams
{
    [XmlIgnore] public int? Quantity { get; set; }

    [XmlAttribute("quantity")]
    public string? QuantityString
    {
        get => Quantity?.ToString();
        set => Quantity = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlAttribute("featureDataKey")] public string? FeatureDataKey { get; set; }
    [XmlAttribute("theme")] public string? Theme { get; set; }
    [XmlAttribute("ignoreCapacity")] public string? IgnoreCapacityString { get; set; }
    [XmlIgnore] public bool IgnoreCapacity => IgnoreCapacityString == "true";
    [XmlAttribute("regenerableResource")] public string? RegenerableResource { get; set; }
    [XmlAttribute("isPopulationItem")] public string? IsPopulationItemString { get; set; }
    [XmlIgnore] public bool IsPopulationItem => IsPopulationItemString == "true";
}

[Serializable]
public class ThemeParkStorageContainer
{
    [XmlElement("slot")] public List<ThemeParkSlotItem> Slots { get; set; } = [];

    public string GetSlotItemName(int slotIndex, string slotType)
    {
        var slot = Slots.ElementAtOrDefault(slotIndex);

        if (slot?.Item is null || slot.Type != slotType)
            throw new Exception($"Slot {slotIndex} is not a {slotType} slot");

        return slot.Item;
    }
}

[Serializable]
public class HotelFloorItem
{
    [XmlAttribute("id")] public int Id { get; set; }
    [XmlAttribute("roomCount")] public int RoomCount { get; set; }
    [XmlAttribute("upgradeCost")] public int UpgradeCost { get; set; }
    [XmlAttribute("upgradeCash")] public int UpgradeCash { get; set; }
    [XmlAttribute("guestUpgradeBonus")] public int GuestUpgradeBonus { get; set; }
    [XmlAttribute("socialBusinessHarvestBonus")] public int SocialBusinessHarvestBonus { get; set; }
    [XmlAttribute("randomModifier")] public string? RandomModifier { get; set; }
}

[Serializable]
public class ThemeParkSlotItem
{
    [XmlAttribute("type")] public string? Type { get; set; }
    [XmlAttribute("item")] public string? Item { get; set; }
    [XmlAttribute("commodityReq")] public int CommodityRequired { get; set; }
}

[Serializable]
public class InventoryItemCostItem
{
    [XmlAttribute("itemName")] public required string ItemName { get; set; }
    [XmlAttribute("amount")] public int Amount { get; set; }
}

[Serializable]
public class AnyDataItem
{
    [XmlAttribute("key")] public required string Key { get; set; }
    [XmlAttribute("value")] public string? Value { get; set; }
}

[Serializable]
public class ItemRewardItem
{
    [XmlAttribute("quantity")] public int Quantity { get; set; } = 1;
    [XmlText] public required string Name { get; set; }
}

[Serializable]
public class BridgePartsContainer
{
    [XmlElement("part")] public required List<BridgePartItem> Parts { get; set; }
}

[Serializable]
public class BridgePartItem
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlIgnore] public int? X { get; set; }

    [XmlAttribute("x")]
    public string? XString
    {
        get => X?.ToString();
        set => X = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlIgnore] public int? Y { get; set; }

    [XmlAttribute("y")]
    public string? YString
    {
        get => Y?.ToString();
        set => Y = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }
}

[Serializable]
public class EnergyCost
{
    [XmlAttribute("build")] public string? Build { get; set; }
    [XmlAttribute("harvest")] public string? Harvest { get; set; }
    [XmlAttribute("open")] public string? Open { get; set; }
    [XmlAttribute("clean")] public string? Clean { get; set; }
    [XmlAttribute("clear")] public string? Clear { get; set; }
    [XmlAttribute("unlockMovement")] public string? UnlockMovement { get; set; }
}

[Serializable]
public class EnergySlotsFilled
{
    [XmlAttribute("amount")] public int Amount { get; set; }
    [XmlAttribute("discount")] public int Discount { get; set; }
}

[Serializable]
public class GatesContainer
{
    [XmlElement("gate")] public required List<GatesItem>? Gates { get; set; }
}

[Serializable]
public class RemodelsContainer
{
    [XmlElement("remodel")] public List<RemodelDefinitionItem> Definitions { get; set; } = [];
}

[Serializable]
public class RemodelDefinitionItem
{
    [XmlAttribute("item")] public required string Item { get; set; }
    [XmlAttribute("gateName")] public string? GateName { get; set; }
    [XmlAttribute("overrideCost")] public int OverrideCost { get; set; }
    [XmlAttribute("overrideCash")] public int OverrideCash { get; set; }
}

[Serializable]
public class GatesItem
{
    [XmlAttribute("name")] public string? Name { get; set; }
    [XmlAttribute("type")] public string? Type { get; set; }
    [XmlAttribute("cashCost")] public int CashCost { get; set; }
    [XmlAttribute("data")] public string? Data { get; set; }
    [XmlAttribute("masteryLevel")] public int MasteryLevel { get; set; }
    [XmlAttribute("dynamicTuning")] public string? DynamicTuning { get; set; }
    [XmlAttribute("sticky")] public bool Sticky { get; set; }
    [XmlAttribute("validate")] public string? Validate { get; set; }
    [XmlElement("key")] public required List<GateKey?> Keys { get; set; }

    public GateKey GetSingleKey()
    {
        return Keys.OfType<GateKey>().Single();
    }
}

[Serializable]
public class GateKey
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("amount")] public int Amount { get; set; }
    [XmlAttribute("keepOnComplete")] public bool KeepOnComplete { get; set; }
    [XmlAttribute("removeAllOnComplete")] public bool RemoveAllOnComplete { get; set; }
    [XmlAttribute("viral")] public string? Viral { get; set; }
    [XmlElement("overrideTable")] public List<QuestOverrideTable> OverrideTables { get; set; } = [];

    [XmlAttribute("cashCost")]
    public string? CashCostString
    {
        get => CashCost?.ToString();
        set => CashCost = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlIgnore] public int? CashCost { get; set; }
    [XmlElement("member")] public List<MemberKey>? Members { get; set; }

    public int GetCrewCost()
    {
        return CashCost ?? GameSettingsManager.Instance.GetSettings().CrewMemberCashCost;
    }
}

[Serializable]
public class MemberKey
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("amount")] public int Amount { get; set; }
}

[Serializable]
public class ShockwaveItem
{
    [XmlAttribute("radius")] public double Radius { get; set; }
}

public class PopulationItem
{
    [XmlAttribute("id")] public string? Id { get; set; }

    [XmlAttribute("min")]
    public string? MinString
    {
        get => Min?.ToString();
        set => Min = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? Min { get; set; }

    [XmlAttribute("max")]
    public string? MaxString
    {
        get => Max?.ToString();
        set => Max = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? Max { get; set; }

    [XmlAttribute("cap")]
    public string? CapString
    {
        get => Cap?.ToString();
        set => Cap = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? Cap { get; set; }

    [XmlIgnore] public int Minimum => Min ?? Max ?? 0;
    [XmlIgnore] public int Maximum => Max ?? Min ?? 0;
}

[Serializable]
public class AppraisalDefinitionItem
{
    [XmlAttribute("id")] public string Id { get; set; } = string.Empty;

    [XmlAttribute("min")]
    public string? MinString
    {
        get => Min?.ToString();
        set => Min = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? Min { get; set; }

    [XmlAttribute("max")]
    public string? MaxString
    {
        get => Max?.ToString();
        set => Max = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? Max { get; set; }

    [XmlAttribute("cap")]
    public string? CapString
    {
        get => Cap?.ToString();
        set => Cap = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlIgnore] public int? Cap { get; set; }

    // The client falls back on the other attribute when one is missing
    public int EffectiveMin => Min ?? Max ?? 0;
    public int EffectiveMax => Max ?? Min ?? 0;
}

[Serializable]
public class UpgradeItem
{
    [XmlAttribute("item")] public required string Name { get; set; }
    [XmlAttribute("cashcost")] public string? CashCost { get; set; }
    [XmlAttribute("IMCM")] public string? MysteryCollectionManager { get; set; }
    [XmlAttribute("lootTableBaseName")] public string? LootTableBaseName { get; set; }
    [XmlElement("requirements")] public UpgradeRequirementsContainer? Requirements { get; set; }
    [XmlElement("rewards")] public UpgradeRewardsContainer? Rewards { get; set; }
    [XmlElement("helpers")] public UpgradeHelpersContainer? Helpers { get; set; }

    public bool IsRandom => Name == "random";

    public int GetRequiredLevel() => int.Parse(Requirements?.GetValue("level") ?? "0");
    public int GetRequiredUpgradeActions() => int.Parse(Requirements?.GetValue("upgrade_actions") ?? "0");
    public int GetRequiredSpecialPrey() => int.Parse(Requirements?.GetValue("special_prey") ?? "0");
    public bool CanCountUpgradeActions() => Requirements?.GetValue("upgrade_actions") is not null;
}

[Serializable]
public class UpgradeRequirementsContainer
{
    [XmlElement("requirement")] public List<UpgradeRequirement> Requirements { get; set; } = [];

    public string? GetValue(string type) => Requirements.FirstOrDefault(x => x.Type == type)?.Value;
}

[Serializable]
public class UpgradeRequirement
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlAttribute("value")] public required string Value { get; set; }
}

[Serializable]
public class UpgradeRewardsContainer
{
    [XmlElement("reward")] public List<UpgradeReward> Rewards { get; set; } = [];
}

[Serializable]
public class UpgradeReward
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlAttribute("value")] public required string Value { get; set; }

    [XmlIgnore]
    public int IntValue => int.Parse(Value);
}

[Serializable]
public class PartyGenreItem
{
    [XmlAttribute("name")] public required string Name { get; set; }
}

[Serializable]
public class PartyGenreRewardsItem
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlElement("reward")] public List<PartyRewardItem> Rewards { get; set; } = [];
}

[Serializable]
public class PartyRewardItem
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlAttribute("name")] public string? Name { get; set; }
    [XmlAttribute("quantity")] public int Quantity { get; set; } = 1;
}

[Serializable]
public class UpgradeHelpersContainer
{
    [XmlElement("helper")] public List<UpgradeHelper> Helpers { get; set; } = [];
}

[Serializable]
public class UpgradeHelper
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlAttribute("max")] public int Max { get; set; }
}

[Serializable]
public class ImageItem
{
    [XmlAttribute("name")] public string? Name { get; set; }
    [XmlAttribute("type")] public string? Type { get; set; }
    [XmlAttribute("direction")] public string? Direction { get; set; }
    [XmlAttribute("url")] public string? Url { get; set; }
    [XmlAttribute("offsetY")] public string? OffsetYString { get; set; }
    [XmlAttribute("height")] public string? HeightString { get; set; }
    [XmlAttribute("className")] public string? ClassName { get; set; }
    [XmlElement("image")] public List<ImageItem> Images { get; set; } = [];
    [XmlElement("asset")] public List<ImageAssetItem> Assets { get; set; } = [];

    [XmlIgnore] public int OffsetY => double.TryParse(OffsetYString, CultureInfo.InvariantCulture, out var value) ? (int)value : 0;
    [XmlIgnore] public int Height => double.TryParse(HeightString, CultureInfo.InvariantCulture, out var value) ? (int)value : 0;
    [XmlIgnore] public bool IsAnimated => ClassName is "AnimatedBitmap" or "AnimatedShaderBitmap";
}

[Serializable]
public class ImageAssetItem
{
    [XmlAttribute("url")] public string? Url { get; set; }
}

[Serializable]
public class MasteryItem
{
    [XmlIgnore] public int? Level { get; set; }

    [XmlAttribute("level")]
    public string? LevelString
    {
        get => Level?.ToString();
        set => Level = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlIgnore] public int? RequiredCount { get; set; }

    [XmlAttribute("req")]
    public string? Req
    {
        get => RequiredCount?.ToString();
        set => RequiredCount = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlIgnore] public int? CashCost { get; set; }

    [XmlAttribute("cashCost")]
    public string? CashCostString
    {
        get => CashCost?.ToString();
        set => CashCost = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlAttribute("bonusMultiplier")] public double BonusMultiplier { get; set; }

    [XmlArray("rewards"), XmlArrayItem("reward")] public List<UpgradeReward> Rewards { get; set; } = [];
}

[Serializable]
public class MechanicsContainer
{
    [XmlElement("gameEventMechanics")] public List<GameEventMechanicsItem>? GameEventMechanics { get; set; }

    public GameEventMechanicsItem? GetMechanicByGameMode(string gameMode)
    {
        return GameEventMechanics?.FirstOrDefault(x => x.GameMode == gameMode);
    }

    public MechanicsContainer GetNonRemovable()
    {
        return new MechanicsContainer
        {
            GameEventMechanics = GameEventMechanics?
                .Select(x => new GameEventMechanicsItem { GameMode = x.GameMode, Mechanics = x.Mechanics?.Where(m => m.NonRemovable).ToList() })
                .Where(x => x.Mechanics?.Count > 0)
                .ToList()
        };
    }
}

[Serializable]
public class MechanicPacksContainer
{
    [XmlElement("mechanicPack")] public List<MechanicPackItem> Packs { get; set; } = [];
}

[Serializable]
public class MechanicPackItem
{
    [XmlAttribute("name")] public string? Name { get; set; }
    [XmlAttribute("validator")] public string? Validator { get; set; }
    [XmlAttribute("default")] public bool IsDefault { get; set; }
    [XmlElement("mechanics")] public MechanicsContainer? Mechanics { get; set; }
}

[Serializable]
public class GameEventMechanicsItem
{
    [XmlAttribute("gameMode")] public string? GameMode { get; set; }
    [XmlElement("mechanic")] public List<MechanicItem>? Mechanics { get; set; }

    public MechanicItem? GetMechanicItemByType(string type)
    {
        return Mechanics?.FirstOrDefault(x => x.Type == type);
    }
}

[Serializable]
public class MechanicItem
{
    [XmlAttribute("className")] public string? ClassName { get; set; }
    [XmlAttribute("nonRemovable")] public bool NonRemovable { get; set; }
    [XmlAttribute("explodeToRect")] public string? ExplodeToRect { get; set; }
    [XmlAttribute("macroPrefix")] public string? MacroPrefix { get; set; }
    [XmlAttribute("upgradeMacroItemName")] public string? UpgradeMacroItemName { get; set; }
    [XmlAttribute("placementValidator")] public string? PlacementValidator { get; set; }
    [XmlAttribute("bonusTable")] public string? BonusTable { get; set; }
    [XmlAttribute("payoutMultipliers")] public string? PayoutMultipliers { get; set; }
    [XmlAttribute("customRefundStats")] public string? CustomRefundStats { get; set; }
    [XmlAttribute("customRefundPercent")] public double CustomRefundPercent { get; set; }
    [XmlAttribute("rewards")] public string? RewardTypes { get; set; }
    [XmlIgnore] public int? Mastery { get; set; }

    [XmlAttribute("mastery")]
    public string? MasteryString
    {
        get => Mastery?.ToString();
        set => Mastery = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }
    [XmlAttribute("type")] public string? Type { get; set; }
    [XmlAttribute("consumableType")] public string? ConsumableType { get; set; }
    [XmlAttribute("consumableQuantity")] public int ConsumableQuantity { get; set; }
    [XmlAttribute("activeDuration")] public int ActiveDuration { get; set; }
    [XmlAttribute("inactiveDuration")] public int InactiveDuration { get; set; }
    [XmlAttribute("maxStreakLength")] public int MaxStreakLength { get; set; }
    [XmlAttribute("freeItem")] public string? FreeItem { get; set; }
    [XmlAttribute("itemNames")] public string? ItemNames { get; set; }
    [XmlAttribute("numSlots")] public int NumSlots { get; set; }
    [XmlAttribute("restrictByKeywords")] public string? RestrictByKeywords { get; set; }
    [XmlAttribute("xOffset")] public int XOffset { get; set; }
    [XmlAttribute("yOffset")] public int YOffset { get; set; }
    [XmlAttribute("action")] public string? Action { get; set; }
    [XmlAttribute("gateName")] public string? GateName { get; set; }
    [XmlAttribute("factoryClass")] public string? FactoryClass { get; set; }
    [XmlAttribute("callback")] public string? Callback { get; set; }
    [XmlAttribute("targetKeyword")] public string? TargetKeyword { get; set; }
    [XmlAttribute("table")] public string? Table { get; set; }
    [XmlAttribute("validate")] public string? Validate { get; set; }
    [XmlAttribute("duration")] public double Duration { get; set; }
    [XmlAttribute("upgradeActionMechanic")] public bool UpgradeActionMechanic { get; set; }
    [XmlAttribute("rollOwner")] public bool RollOwner { get; set; }
    [XmlAttribute("trackCustomerSources")] public bool TrackCustomerSources { get; set; }
    [XmlAttribute("mysteryBusinessReq")] public int MysteryBusinessReq { get; set; }
    [XmlAttribute("countSelf")] public bool CountSelf { get; set; }
    [XmlAttribute("previousState")] public string? PreviousState { get; set; }
    [XmlAttribute("counter")] public string? Counter { get; set; }
    [XmlAttribute("numRequired")] public int NumRequired { get; set; }
    [XmlAttribute("finishWithCash")] public int FinishWithCash { get; set; }
    [XmlAttribute("terminalKeyword")] public string? TerminalKeyword { get; set; }
    [XmlAttribute("FTUETable")] public string? FtueTable { get; set; }
    [XmlAttribute("validateSpecial")] public string? ValidateSpecial { get; set; }
    [XmlAttribute("specialRandomModifiers")] public string? SpecialRandomModifiers { get; set; }
    [XmlAttribute("defaultRandomModifiers")] public string? DefaultRandomModifiers { get; set; }
    [XmlAttribute("customKey")] public string? CustomKey { get; set; }
    [XmlAttribute("domain")] public string? Domain { get; set; }
    [XmlAttribute("value")] public int Value { get; set; }
    [XmlElement("reward")] public List<MechanicReward> Rewards { get; set; } = [];
    [XmlElement("randomModifiers")] public RandomModifiers? RandomModifiers { get; set; }

    public bool AllowsItem(GameItem? item)
    {
        if (RestrictByKeywords is null) return true;
        if (item is null) return false;

        return RestrictByKeywords.Split(',').Any(item.HasKeyword);
    }
}

[Serializable]
public class MechanicReward
{
    [XmlAttribute("type")] public required string Type { get; set; }
    [XmlAttribute("amount")] public int Amount { get; set; }
}

[Serializable]
public class StorageUnitItem
{
    [XmlAttribute("name")] public string? Name { get; set; }
    [XmlElement("storageType")] public string? StorageType { get; set; }
    [XmlElement("storageKey")] public string? StorageKey { get; set; }
    [XmlElement("initialCapacity")] public int InitialCapacity { get; set; }
    [XmlElement("maxCapacity")] public int MaxCapacity { get; set; }
}

[Serializable]
public class CommodityItem
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("capacity")] public int Capacity { get; set; }
    [XmlAttribute("default")] public int Default { get; set; }
    [XmlAttribute("bonus")] public int Bonus { get; set; }
}

[Serializable]
public class RegenerableRewardItem
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("amount")] public int Amount { get; set; }
}

[Serializable]
public class RegenerableResourceItem
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("regenInterval")] public int RegenInterval { get; set; }
    [XmlAttribute("regenAmount")] public int RegenAmount { get; set; }
    [XmlAttribute("regenCap")] public int RegenCap { get; set; }
}

[Serializable]
public class WorkersDefinitionItem
{
    [XmlAttribute("cashCost")] public int CashCost { get; set; }
    [XmlAttribute("amount")] public int Amount { get; set; }
    [XmlElement("worker")] public List<WorkerSlotItem> Members { get; set; } = [];

    // client falls back to the amount attribute when no members are defined (WorkersDefinition::loadObject)
    public int GetMaxWorkers()
    {
        return Members.Count > 0 ? Members.Count : Amount;
    }
}

[Serializable]
public class WorkerSlotItem
{
}

[Serializable]
public class HarvestLoopConfigItem
{
    [XmlElement("timerDuration")] public int TimerDuration { get; set; }
    [XmlElement("sleepDuration")] public int SleepDuration { get; set; }
    [XmlElement("lockOnKeyword")] public string? LockOnKeyword { get; set; }
    [XmlElement("requiredCoupon")] public string? RequiredCoupon { get; set; }
    [XmlElement("cash")] public int Cash { get; set; }
    [XmlElement("energyGain")] public int EnergyGain { get; set; }
    [XmlElement("boostSeconds")] public int BoostSeconds { get; set; }
    [XmlElement("overrideDuration")] public string? OverrideDuration { get; set; }

    public IEnumerable<string> GetRequiredCoupons()
    {
        return RequiredCoupon?.Split(',') ?? [];
    }

    // TimedHarvestableResource::closeTS, overrideDuration is "coupon:seconds,..."
    public int GetTimerDuration(string? appliedCoupon)
    {
        var overrideDuration = OverrideDuration?.Split(',')
            .Select(x => x.Split(':'))
            .FirstOrDefault(x => x.Length == 2 && x[0] == appliedCoupon);

        return overrideDuration is not null ? int.Parse(overrideDuration[1]) : TimerDuration;
    }
}

[Serializable]
public class HarvestBonusesContainer
{
    [XmlElement("bonus")] public List<HarvestBonusItem> Bonuses { get; set; } = [];
}

[Serializable]
public class HarvestBonusItem
{
    [XmlAttribute("name")] public string? Name { get; set; }
    [XmlAttribute("field")] public string? Field { get; set; }
    [XmlAttribute("percentModifier")] public double PercentModifier { get; set; }
}

[Serializable]
public class HarvestMechanicDataItem;

[Serializable]
public class WorldRectsContainer
{
    [XmlElement("worldRect")] public required List<WorldRectItem> WorldRects { get; set; }
}

[Serializable]
public class WorldRectItem
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlElement("width")] public int Width { get; set; }
    [XmlElement("height")] public int Height { get; set; }
    [XmlElement("mapRects")] public List<WorldRectMapRect> MapRects { get; set; } = [];
    [XmlElement("objects")] public required WorldRectObjectsContainer Objects { get; set; }
}

[Serializable]
public class WorldRectMapRect
{
    [XmlElement("x")] public int X { get; set; }
    [XmlElement("y")] public int Y { get; set; }
    [XmlElement("width")] public int Width { get; set; }
    [XmlElement("height")] public int Height { get; set; }
}

[Serializable]
public class WorldRectObjectsContainer
{
    [XmlElement("object")] public required List<WorldRectObject> Objects { get; set; }
}

[Serializable]
public class WorldRectObject
{
    [XmlAttribute("id")] public required string Id { get; set; }
    [XmlAttribute("itemName")] public required string ItemName { get; set; }
    [XmlAttribute("useConstructionSite")] public string? UseConstructionSite { get; set; }
    [XmlAttribute("contract")] public string? Contract { get; set; }
    [XmlAttribute("state")] public string? State { get; set; }
    [XmlIgnore] public int? ReadyIn { get; set; }

    [XmlAttribute("readyin")]
    public string? ReadyInString
    {
        get => ReadyIn?.ToString();
        set => ReadyIn = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlAttribute("direction")] public int Direction { get; set; }
    [XmlAttribute("x")] public int X { get; set; }
    [XmlAttribute("y")] public int Y { get; set; }
}