using Microsoft.Extensions.Logging;
using System.Text.Json.Nodes;
using System.Xml.Serialization;
using CityVilleDotnet.Common.Global;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;

namespace CityVilleDotnet.Common.Settings;

public class GameSettingsManager
{
    private static GameSettingsManager? _instance;
    private static readonly object Lock = new();
    public static readonly HashSet<string> GlobalTableModifierTypes = [];
    public static readonly HashSet<string> UnsupportedGlobalTables = [];
    private readonly Dictionary<string, GameItem?> _items;
    private readonly Dictionary<string, RandomModifierTable> _randomModifiers;
    private readonly Dictionary<string, RandomModifierPack> _randomModifierPacks;
    private readonly Dictionary<string, LootTable> _lootTables;
    private readonly Dictionary<string, WorldRectItem> _worldRects;
    private readonly Dictionary<string, DynamicExpansionItem> _dynamicExpansions;
    private readonly Dictionary<string, WorldConfigItem> _worldConfigs;
    private readonly Dictionary<string, ValidateItem> _validators;
    private readonly Dictionary<string, TieredValueItem> _tieredValues;
    private readonly Dictionary<string, AssetPlaceholder> _assetPlaceholders;
    private List<string> _globalTableProviders = [];
    private readonly List<string> _mechanicPackItemNames = [];
    private List<string> _featureDataCountedItems = [];
    private Dictionary<string, List<string>> _addToWorldCallbackItems = [];
    private FarmingSettings? _farmSettings;
    private List<LevelItem> _levels = [];
    private List<LightLevelItem> _lightLevels = [];
    private List<ReputationItem> _reputationLevels = [];
    private List<CollectionSetting> _collections = [];
    private Dictionary<string, List<ExpansionSetting>> _expansionGates = [];
    private List<PreyGroupSetting> _preyGroups = [];
    private List<GateTuningItem> _gateTunings = [];
    private List<CommodityItem> _commodities = [];
    private List<RegenerableResourceItem> _regenerableResources = [];
    private List<DailyBonusDay> _dailyBonusDays = [];
    private List<CraftCollection> _craftCollections = [];
    private Dictionary<string, ViralSetting> _virals = [];
    private Dictionary<string, FeedCreative> _feedCreatives = [];
    private List<GameItem> _giftableItems = [];
    private List<GrantItemSetting> _grantItems = [];
    private Dictionary<string, SunsetSetting> _sunsets = [];
    private Dictionary<string, TicketSetting> _tickets = [];
    private Dictionary<string, CorporationSetting> _corporations = [];
    private Dictionary<string, EarlyUnlockSetting> _earlyUnlocks = [];
    private int[] _weatherForecast = [];
    private Dictionary<string, string> _runtimeVars = [];
    private Dictionary<string, int> _experiments = [];
    private bool _isInitialized;

    private GameSettingsManager()
    {
        _items = new Dictionary<string, GameItem?>();
        _randomModifiers = new Dictionary<string, RandomModifierTable>();
        _randomModifierPacks = new Dictionary<string, RandomModifierPack>();
        _lootTables = new Dictionary<string, LootTable>();
        _worldRects = new Dictionary<string, WorldRectItem>();
        _dynamicExpansions = new Dictionary<string, DynamicExpansionItem>();
        _worldConfigs = new Dictionary<string, WorldConfigItem>();
        _validators = new Dictionary<string, ValidateItem>();
        _tieredValues = new Dictionary<string, TieredValueItem>();
        _assetPlaceholders = new Dictionary<string, AssetPlaceholder>(StringComparer.OrdinalIgnoreCase);
        _isInitialized = false;
    }

    public static GameSettingsManager Instance
    {
        get
        {
            if (_instance is null)
            {
                lock (Lock)
                {
                    _instance ??= new GameSettingsManager();
                }
            }

            return _instance;
        }
    }

    public void Initialize(ILogger<GameSettingsManager> logger, string path = "wwwroot/gameSettings_rev2013.xml")
    {
        if (_isInitialized)
            return;

        if (!File.Exists(path))
        {
            logger.LogError("Missing file assets ({Path})", path);
            return;
        }

        var serializer = new XmlSerializer(typeof(GameSettings.GameSettings));
        int derivedItemsCount;

        using (var fileStream = new FileStream(path, FileMode.Open))
        {
            var content = serializer.Deserialize(fileStream);

            if (content is null)
            {
                logger.LogError("Can't deserialize gameSettings.xml file");
                return;
            }

            var gameSettings = (GameSettings.GameSettings)content;

            foreach (var item in gameSettings.Items.Items)
            {
                if (item?.Name is not null)
                {
                    _items[item.Name] = item;
                }
            }
            
            var mechanicPacks = gameSettings.MechanicPacks?.Packs
                .Where(x => x.Name is not null)
                .ToDictionary(x => x.Name!, x => x.Mechanics);

            if (mechanicPacks is not null)
            {
                foreach (var item in _items.Values)
                {
                    if (item?.MechanicPack is null || item.Mechanics is not null) continue;

                    if (mechanicPacks.TryGetValue(item.MechanicPack, out var mechanics))
                        item.Mechanics = mechanics;
                }
            }

            derivedItemsCount = GameItemInheritance.Resolve(_items);

            foreach (var item in _items.Values)
            {
                if (item?.MechanicPacks is null || mechanicPacks is null) continue;

                item.BuildMechanicPackItems(mechanicPacks);
                _mechanicPackItemNames.Add(item.Name);
            }

            foreach (var item in _items.Values)
            {
                if (item?.SizeX is null || item.SizeY is null) continue;

                foreach (var image in item.Images.Where(x => x.Name == "static" || x.Name?.StartsWith("stage_") == true))
                {
                    foreach (var (url, placeholder) in AssetPlaceholders.FromStaticImage(image, item.SizeX.Value, item.SizeY.Value))
                    {
                        _assetPlaceholders.TryAdd(url, placeholder);
                    }
                }
            }

            var images = _items.Values
                .OfType<GameItem>()
                .Where(x => !x.Name.StartsWith("npc_", StringComparison.OrdinalIgnoreCase))
                .SelectMany(x => x.Images)
                .ToList();

            foreach (var (url, placeholder) in AssetPlaceholders.FromAnimations(images))
            {
                _assetPlaceholders.TryAdd(url, placeholder);
            }

            foreach (var item in gameSettings.Modifiers.Table)
            {
                _randomModifiers[item.Name] = item;

                foreach (var roll in _randomModifiers[item.Name].Rolls)
                {
                    roll.OnDeserialized();
                }
            }

            if (gameSettings.ModifierPacks?.Packs is not null)
            {
                foreach (var pack in gameSettings.ModifierPacks.Packs)
                {
                    _randomModifierPacks[pack.Id] = pack;
                }
            }

            if (gameSettings.LootTables?.Tables is not null)
            {
                foreach (var lootTable in gameSettings.LootTables.Tables)
                {
                    _lootTables[lootTable.Name] = lootTable;
                }
            }

            _levels = gameSettings.Levels.Levels;
            _lightLevels = gameSettings.LightLevels?.Levels ?? [];
            _reputationLevels = gameSettings.Reputation.Levels;
            _farmSettings = gameSettings.Farming;

            foreach (var collection in gameSettings.Collections.Collections)
            {
                collection.TradeInRewards.OnDeserialized();
                collection.OneTimeRewards.ForEach(x => x.OnDeserialized());
            }

            _collections = gameSettings.Collections.Collections;
            _expansionGates = gameSettings.Expansions.ExpansionGates.ToDictionary(x => x.Name, x => x.Expansions.Expansions);

            foreach (var worldRect in gameSettings.WorldRects.WorldRects)
            {
                _worldRects[worldRect.Name] = worldRect;
            }

            if (gameSettings.DynamicExpansions is not null)
            {
                foreach (var dynamicExpansion in gameSettings.DynamicExpansions.Expansions)
                {
                    _dynamicExpansions[dynamicExpansion.Id] = dynamicExpansion;
                }
            }

            if (gameSettings.WorldConfigs is not null)
            {
                foreach (var worldConfig in gameSettings.WorldConfigs.WorldConfigs)
                {
                    _worldConfigs[worldConfig.Name] = worldConfig;
                }
            }

            if (gameSettings.TieredValues is not null)
            {
                foreach (var tieredValue in gameSettings.TieredValues.Values)
                {
                    _tieredValues[tieredValue.Name] = tieredValue;
                }
            }

            if (gameSettings.Validators is not null)
            {
                foreach (var validator in gameSettings.Validators.Validators)
                {
                    _validators[validator.Name] = validator;
                }
            }

            _preyGroups = gameSettings.PreyGroups?.Groups ?? [];
            _gateTunings = gameSettings.DynamicTunings?.GateTunings ?? [];
            _commodities = gameSettings.Commodities;
            _regenerableResources = gameSettings.RegenerableResources;
            _dailyBonusDays = gameSettings.DailyBonus?.Days ?? [];
            _virals = gameSettings.Virals.DistinctBy(x => x.Name).ToDictionary(x => x.Name);
            _grantItems = gameSettings.GrantItems;
            _sunsets = gameSettings.Sunsets.GroupBy(x => x.Theme).ToDictionary(x => x.Key, x => x.Last());
            _tickets = gameSettings.Tickets.GroupBy(x => x.Name).ToDictionary(x => x.Key, x => x.Last());
            _corporations = gameSettings.Corporations.ToDictionary(x => x.Name);
            _earlyUnlocks = gameSettings.EarlyUnlocks.ToDictionary(x => x.Name);

            var globalTableMechanics = _items.Values
                .SelectMany(x => x?.Mechanics?.GameEventMechanics ?? [])
                .SelectMany(x => (x.Mechanics ?? [])
                    .Where(m => m.ClassName == "GlobalTableModifierMechanic")
                    .Select(m => (x.GameMode, Mechanic: m)))
                .ToList();

            GlobalTableModifierTypes.UnionWith(globalTableMechanics
                .Where(x => x.Mechanic.Type is not null)
                .Select(x => x.Mechanic.Type!));

            // tables removed on load/onAddToWorld or added on postExplode (glass factory) can't be derived from world objects, ignored for now
            UnsupportedGlobalTables.UnionWith(globalTableMechanics
                .Where(x => x.Mechanic.Table is not null && (x.Mechanic.Action == "remove" ? x.GameMode is "load" or "onAddToWorld" : x.GameMode == "postExplode"))
                .Select(x => x.Mechanic.Table!));

            _globalTableProviders = _items.Values
                .Where(x => x is not null && x.GetGlobalTableModifiers().Count > 0)
                .Select(x => x!.Name)
                .ToList();

            _featureDataCountedItems = _items.Values
                .Where(x => x is not null && (x.TrackCountInFeatureData || x.Type == "garden"))
                .Select(x => x!.Name)
                .ToList();

            _addToWorldCallbackItems = _items.Values
                .Where(x => x is not null)
                .SelectMany(x => x!.GetAddToWorldCallbacks().Select(m => (Key: $"{m.FactoryClass}::{m.Callback}", x.Name)))
                .GroupBy(x => x.Key)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Name).Distinct().ToList());
        }

        logger.LogInformation("Loaded gameSettings.xml with {ItemsCount} items ({DerivedItemsCount} derived from a parent item)", _items.Count, derivedItemsCount);
        logger.LogInformation("Loaded {LevelsCount} levels", _levels.Count);
        logger.LogInformation("Loaded {ReputationLevelsCount} social levels", _reputationLevels.Count);
        logger.LogInformation("Loaded {RandomModifiersCount} random modifiers", _randomModifiers.Count);
        logger.LogInformation("Loaded {RandomModifierPacksCount} random modifier packs", _randomModifierPacks.Count);
        logger.LogInformation("Loaded {LootTablesCount} loot tables", _lootTables.Count);
        logger.LogInformation("Loaded {CollectionsCount} collections", _collections.Count);
        logger.LogInformation("Loaded {WorldRectsCount} world rects", _worldRects.Count);
        logger.LogInformation("Loaded {ExpansionGatesCount} expansion gates", _expansionGates.Count);
        logger.LogInformation("Loaded {DynamicExpansionsCount} dynamic expansions", _dynamicExpansions.Count);
        logger.LogInformation("Loaded {WorldConfigsCount} world configs", _worldConfigs.Count);
        logger.LogInformation("Loaded {ValidatorsCount} validators", _validators.Count);
        logger.LogInformation("Loaded {GlobalTableProvidersCount} global table providers", _globalTableProviders.Count);
        logger.LogInformation("Loaded {AddToWorldCallbacksCount} add to world callbacks", _addToWorldCallbackItems.Count);
        logger.LogInformation("Loaded {AssetPlaceholdersCount} asset placeholders", _assetPlaceholders.Count);
        logger.LogInformation("Loaded {PreyGroupsCount} prey groups", _preyGroups.Count);

        var craftCollectionsPath = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, "craft_collections.xml");

        if (File.Exists(craftCollectionsPath))
        {
            using var craftStream = new FileStream(craftCollectionsPath, FileMode.Open);
            var craftCollections = (CraftCollectionsContainer?)new XmlSerializer(typeof(CraftCollectionsContainer)).Deserialize(craftStream);
            _craftCollections = craftCollections?.Collections ?? [];
        }

        logger.LogInformation("Loaded {CraftCollectionsCount} craft collections", _craftCollections.Count);
        logger.LogInformation("Loaded {ViralsCount} virals", _virals.Count);

        // only giftable items, without quest and event drops and no lootables, that was done in server side, implement it later
        _giftableItems = _items.Values
            .OfType<GameItem>()
            .Where(x => x.GiftableString == "true" && x.LootableString != "true" && !x.Name.StartsWith("quest_item_") && !x.Name.StartsWith("item_") && !x.Name.EndsWith("_drop") && !x.Name.Contains("lootdrop") && !x.Name.Contains("doober"))
            .OrderBy(x => x.Name)
            .ToList();

        var creativesPath = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, "creatives.xml");

        if (File.Exists(creativesPath))
        {
            using (var creativesStream = new FileStream(creativesPath, FileMode.Open))
            {
                var creatives = (CreativesContainer?)new XmlSerializer(typeof(CreativesContainer)).Deserialize(creativesStream);
                _feedCreatives = (creatives?.Feeds ?? []).DistinctBy(x => x.Name).ToDictionary(x => x.Name);
            }
        }
        else
        {
            logger.LogWarning("Missing creatives file ({Path})", creativesPath);
        }

        logger.LogInformation("Loaded {FeedCreativesCount} feed creatives", _feedCreatives.Count);

        _isInitialized = true;
    }

    public CraftCollection? GetCraftCollection(string name)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _craftCollections.FirstOrDefault(x => x.Name == name);
    }

    public IReadOnlyList<CraftCollection> GetCraftCollections()
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _craftCollections;
    }

    public ViralSetting? GetViral(string name)
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("GameSettingsManager not initialized");
        }

        return _virals.GetValueOrDefault(name);
    }

    public IReadOnlyList<GameItem> GetGiftableItems()
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("GameSettingsManager not initialized");
        }

        return _giftableItems;
    }

    public FeedCreative? GetFeedCreative(string name)
    {
        if (!_isInitialized)
        {
            throw new InvalidOperationException("GameSettingsManager not initialized");
        }

        return _feedCreatives.GetValueOrDefault(name);
    }

    public IEnumerable<GameItem> GetItems()
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _items.Values.OfType<GameItem>();
    }

    public GameItem? GetItem(string itemName)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _items.TryGetValue(itemName, out var item) ? item : null;
    }

    // GameSettingsInit::getCommodityBonus
    public List<DailyBonusDay> GetDailyBonusDays(IReadOnlyDictionary<string, int> experiments)
    {
        return _dailyBonusDays.Where(x => x.IsInExperiment(experiments)).ToList();
    }

    public int GetCommodityBonus(string? commodityName)
    {
        return _commodities.FirstOrDefault(x => x.Name == commodityName)?.Bonus ?? 0;
    }

    public RegenerableResourceItem GetRegenerableResource(string name)
    {
        return _regenerableResources.FirstOrDefault(x => x.Name == name) ?? throw new Exception($"Can't find regenerable resource {name}");
    }

    public IReadOnlyList<PreyGroupSetting> GetPreyGroups()
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _preyGroups;
    }

    public PreyGroupSetting? GetPreyGroup(string groupId)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _preyGroups.FirstOrDefault(x => x.Id == groupId);
    }

    public PreyGroupSetting? GetPreyGroupByHubName(string itemName)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _preyGroups.FirstOrDefault(x => x.GetHubByName(itemName) is not null);
    }

    public AssetPlaceholder? GetAssetPlaceholder(string url)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _assetPlaceholders.GetValueOrDefault(url);
    }

    public List<string> GetOrderedUpgradeChainByRoot(string root)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        var chain = new List<string>();
        var item = GetItem(root);

        while (item is not null)
        {
            chain.Add(item.Name);
            item = item.Upgrade?.Name is not null ? GetItem(item.Upgrade.Name) : null;
        }

        return chain;
    }

    public GameItem? GetItemByTimedType(string timedType)
    {
        return GetItems().FirstOrDefault(x => x.TimedType == timedType);
    }

    public IReadOnlyList<GameItem> GetItemsByKeyword(string keyword)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _items.Select(x => x.Value).OfType<GameItem>().Where(x => x.HasKeyword(keyword)).ToList();
    }

    public RandomModifierTable? GetRandomModifier(string name)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _randomModifiers.TryGetValue(name, out var item) ? item : null;
    }

    public LootTable? GetLootTable(string name)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _lootTables.TryGetValue(name, out var table) ? table : null;
    }

    public List<RandomModifier>? GetRandomModifierPackModifiers(string packId)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _randomModifierPacks.TryGetValue(packId, out var pack) ? pack.Modifiers : null;
    }

    public IReadOnlyCollection<LevelItem> GetLevels()
    {
        return _levels.AsReadOnly();
    }

    public IReadOnlyList<LightLevelItem> GetLightLevels()
    {
        return _lightLevels.AsReadOnly();
    }

    public IReadOnlyCollection<ReputationItem> GetSocialLevels()
    {
        return _reputationLevels.AsReadOnly();
    }

    public string? GetCollectionByItemName(string itemName)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        foreach (var collection in _collections)
        {
            if (collection.Collectables.Collectables.Any(c => c.Name == itemName))
            {
                return collection.Name;
            }
        }

        return null;
    }

    public CollectionSetting? GetCollectionByName(string collectionName)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _collections.FirstOrDefault(x => x.Name == collectionName);
    }

    public DynamicExpansionItem? GetDynamicExpansion(string name)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _dynamicExpansions.TryGetValue(name, out var item) ? item : null;
    }

    public WorldRectItem? GetWorldRect(string name)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _worldRects.TryGetValue(name, out var rect) ? rect : null;
    }

    public WorldConfigItem? GetWorldConfig(string name)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _worldConfigs.TryGetValue(name, out var config) ? config : null;
    }

    public IReadOnlyList<string> GetMechanicPackItemNames()
    {
        return _mechanicPackItemNames;
    }

    public ValidateItem? GetValidator(string name)
    {
        return _validators.GetValueOrDefault(name);
    }

    public List<GrantItemSetting> GetGrantItems()
    {
        return _grantItems;
    }

    public SunsetSetting? GetSunset(string theme)
    {
        return _sunsets.GetValueOrDefault(theme);
    }

    public EarlyUnlockSetting? GetEarlyUnlock(string name)
    {
        return _earlyUnlocks.GetValueOrDefault(name);
    }

    public void ApplySunsetOverrides(string? json)
    {
        if (string.IsNullOrEmpty(json) || JsonNode.Parse(json) is not JsonObject overrides) return;

        foreach (var (theme, dates) in overrides)
        {
            if (dates?["startDate"] is null || dates["endDate"] is not { } endDate) continue;

            _sunsets[theme] = new SunsetSetting { Theme = theme, EndDate = endDate.GetValue<string>() };
        }
    }

    public void LoadRuntimeVars(Dictionary<string, string> runtimeVars)
    {
        _runtimeVars = runtimeVars;
    }

    public void LoadExperiments(Dictionary<string, int> experiments)
    {
        _experiments = experiments;
    }

    public Dictionary<string, int> GetExperiments()
    {
        return _experiments;
    }

    public string? GetRuntimeVar(string? name)
    {
        return name is null ? null : _runtimeVars.GetValueOrDefault(name);
    }

    public int GetRuntimeInt(string? name, string? path = null, int defaultValue = -1)
    {
        var value = GetRuntimeVar(name);

        if (value is not null && path is not null)
        {
            value = JsonNode.Parse(value)?[path]?.ToString();
        }

        return int.TryParse(value, out var number) ? number : defaultValue;
    }

    public void LoadWeatherForecast(string? json)
    {
        if (string.IsNullOrEmpty(json) || JsonNode.Parse(json)?["forecast"] is not JsonArray forecast) return;

        _weatherForecast = forecast.GetValues<int>().ToArray();
    }

    public bool IsRaining()
    {
        if (_weatherForecast.Length == 0)
        {
            return false;
        }

        var weatherDay = (ServerUtils.GetCurrentTimeSeconds() - 7 * 60 * 60) / (24 * 60 * 60);

        return _weatherForecast[weatherDay % _weatherForecast.Length] == 1;
    }

    public TicketSetting? GetTicket(string theme)
    {
        return _tickets.GetValueOrDefault(theme);
    }

    // CorporationManager::initializeFromXml
    public List<string> GetCorporationProfitTables(string corporationType)
    {
        return _corporations.GetValueOrDefault(corporationType)?.ProfitTables?.Names?.Split(',').ToList() ?? [];
    }

    public List<string> GetCorporationBusinessNames(string corporationType)
    {
        return _corporations.GetValueOrDefault(corporationType)?.BusinessNames?.Names?.Split(',').ToList() ?? [];
    }

    public List<string> GetAllCorporationBusinessNames()
    {
        return _corporations.Keys.SelectMany(GetCorporationBusinessNames).ToList();
    }

    public bool IsValidatorSatisfied(string? validatorName, int playerLevel)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        if (string.IsNullOrEmpty(validatorName)) return true;

        if (!_validators.TryGetValue(validatorName, out var validator))
        {
            StaticLogger.Current.LogWarning("Can't find validator {ValidatorName}", validatorName);
            return false;
        }

        return validator.IsValid(playerLevel);
    }

    public int GetTieredValue(string? tableName, int tier)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        if (string.IsNullOrEmpty(tableName)) return 0;

        if (!_tieredValues.TryGetValue(tableName, out var tieredValue)) return 0;

        return int.TryParse(tieredValue.GetAmount(tier), out var amount) ? amount : 0;
    }

    // DynamicTuningManager::getGateModifiedAmount, experiment tunings are skipped (variant 0)
    public int GetGateTunedAmount(string? tuningName, string hook, int playerLevel, int amount)
    {
        if (string.IsNullOrEmpty(tuningName)) return amount;

        // DynamicTuningManager.TIERS: highest level of each tier
        int[] tierMaxLevels = [25, 45, 70, 90];
        var tier = tierMaxLevels.Count(max => playerLevel > max) + 1;

        var tuning = _gateTunings
            .Where(x => x.Name == tuningName && x.Hook == hook && x.Experiment is null)
            .SelectMany(x => x.Tiers)
            .FirstOrDefault(x => x.Id == tier);

        return tuning?.Apply(amount) ?? amount;
    }

    public List<string> GetGlobalTableProviders()
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return _globalTableProviders;
    }

    // Items whose AddToWorldMechanic calls one of the factoryClass static callbacks when placed
    public List<string> GetItemsByAddToWorldCallback(string factoryClass, params string[] callbacks)
    {
        if (!_isInitialized)
            throw new InvalidOperationException("GameSettingsManager not initialized");

        return callbacks
            .SelectMany(x => _addToWorldCallbackItems.GetValueOrDefault($"{factoryClass}::{x}") ?? [])
            .Distinct()
            .ToList();
    }

    public List<string> GetFeatureDataCountedItems()
    {
        return _featureDataCountedItems;
    }

    public IReadOnlyList<ExpansionSetting> GetExpansions(string gateName)
    {
        return _expansionGates[gateName].AsReadOnly();
    }

    public FarmingSettings GetSettings()
    {
        return _farmSettings ?? throw new InvalidOperationException("Farming settings not initialized");
    }
}