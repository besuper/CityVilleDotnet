using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Global;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.GameEntities;
using Microsoft.Extensions.Logging;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public Guid Id { get; }
    public int Snuid { get; set; }
    public static readonly TimeSpan OnlineThreshold = TimeSpan.FromMinutes(1);

    public DateTimeOffset LastTrackingTimestamp { get; private set; }
    public bool SfxDisabled { get; private set; }
    public bool MusicDisabled { get; private set; }
    public bool GraphicsLowQuality { get; private set; }
    public bool NightModeActive { get; private set; }
    public bool WeatherEffectDisabled { get; private set; }
    public List<InventoryItem> InventoryItems { get; set; } = [];
    public int Gold { get; private set; }
    public int Goods { get; private set; }
    public int PremiumGoods { get; private set; }
    public int Cash { get; private set; }
    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }
    public int SocialLevel { get; private set; } = 1;
    public int SocialXp { get; private set; }
    public int Energy { get; private set; }
    public int EnergyMax { get; private set; }
    public bool OnePlusEnergy { get; private set; }
    public long TimeBeforeNextEnergy { get; private set; }
    public List<SeenFlag> SeenFlags { get; set; } = new();
    public List<PlayerTimestamp> Timestamps { get; private set; } = [];
    public List<Coupon> Coupons { get; set; } = [];
    public int ExpansionsPurchased { get; private set; }
    public int PopulationObservedOnLastExpansion { get; private set; }
    public int FranchiseUnlocksPurchased { get; private set; }
    public List<Collection> Collections { get; private set; } = [];
    public List<LicenseItem> Licenses { get; set; } = [];
    public List<Franchise> Franchises { get; set; } = [];
    public List<PreyGroup> PreyGroups { get; private set; } = [];
    public int RollCounter { get; private set; }
    public List<FeatureRollCounter> FeatureRollCounters { get; private set; } = [];
    public List<Flag> Flags { get; private set; } = [];
    public List<GlobalTableOverride> GlobalTableOverrides { get; private set; } = [];
    public List<WishlistItem> Wishlist { get; private set; } = [];
    public bool IsNew { get; private set; } = true;
    public bool FirstDay { get; private set; } = true;
    public DateTimeOffset CreationTimestamp { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public List<LotOrder> LotOrders { get; set; } = [];
    public List<VisitorHelpOrder> VisitorHelpOrders { get; set; } = [];
    public List<Mastery> Masteries { get; set; } = [];
    public List<World> Worlds { get; set; } = [];
    public string? ProfilePictureUrl { get; set; }
    public List<Quest> Quests { get; } = [];
    public List<Friend> Friends { get; } = [];
    public ApplicationUser? AppUser { get; private set; }
    public WorldType LastPlayedWorldType { get; private set; } = WorldType.Main;
    public WorldType VisitedWorldType { get; private set; } = WorldType.Main;

    public Player()
    {
    }

    public Player(ApplicationUser appUser, World world)
    {
        var settings = GameSettingsManager.Instance.GetSettings();
        
        Id = Guid.NewGuid();
        Cash = settings.StartingCash;
        Gold = settings.StartingGold;
        Energy = settings.StartingEnergy;
        EnergyMax = settings.StartingEnergyMax;
        TimeBeforeNextEnergy = ServerUtils.GetCurrentTime();
        Goods = settings.StartingCommodities;
        Xp = settings.StartingXp;
        Level = settings.StartingLevel;
        PremiumGoods = 0;
        Username = appUser.UserName!;
        CreationTimestamp = DateTimeOffset.Now;
        Worlds.Add(world);
        AppUser = appUser;

        Quests.Add(Quest.Create(this, "q_rename_city", 1, QuestType.Active));
    }

    // Player::addCollectable
    public void AddItemToCollection(string collectionName, string itemName, int amount = 1)
    {
        var collection = GetOrCreateCollection(collectionName);
        collection.AddItem(itemName, amount);

        var setting = GameSettingsManager.Instance.GetCollectionByName(collectionName);

        if (setting is null)
        {
            return;
        }

        var owned = CountCollectableByName(itemName);
        var pickUpRewards = setting.Collectables.Collectables.FirstOrDefault(x => x.Name == itemName)?.PickUpRewards;

        if (pickUpRewards is not null)
        {
            GrantPickUpRewards(pickUpRewards, owned - amount, owned);
        }

        if (setting.IsAutoTradeIn() && !setting.IsTradeInRemove() && setting.Collectables.Collectables.All(x => CountCollectableByName(x.Name) >= x.TradeInCount * (collection.TradeIns + 1)))
        {
            collection.Complete();
            GrantCollectionRewards(setting.GetTradeInRewards(collection.TradeIns));

            if (setting.OneTimeRewards.Count > 0)
            {
                collection.TradeIn();
            }
        }
    }

    // Collection::grantPickUpReward
    private void GrantPickUpRewards(PickUpRewards rewards, int ownedBefore, int ownedAfter)
    {
        foreach (var (type, reward) in rewards.GetReached(ownedBefore, ownedAfter))
        {
            switch (type)
            {
                case "xp":
                    AddXp(reward.Amount);
                    break;
                case "coin":
                    AddCoins(reward.Amount);
                    break;
                case "goods":
                    AddGoods(reward.Amount);
                    break;
                case "energy":
                    AddEnergy(reward.Amount);
                    break;
                case "permits":
                    AddItem("permits", reward.Amount);
                    break;
                case "item":
                    AddItem(reward.Name!, reward.Amount);
                    break;
            }
        }
    }

    private Collection GetOrCreateCollection(string collectionName)
    {
        var collection = Collections.FirstOrDefault(x => x.Name == collectionName);

        if (collection is null)
        {
            collection = new Collection(collectionName);
            Collections.Add(collection);
        }

        return collection;
    }

    public List<InventoryItem> OnMysteryCollectibleAdd(string itemName)
    {
        return GameSettingsManager.Instance.GetItem(itemName)?.HasMysteryCollectibleAddCheck() == true ? GrantMysteryCollectibleToken(itemName) : [];
    }

    // From IMysteryCollectionManager::grantCollectibleToken, the collection is traded in from the inventory once all its tokens are owned
    public List<InventoryItem> GrantMysteryCollectibleToken(string upgradedItemName)
    {
        var tokenName = $"{upgradedItemName}_token";
        var collectionName = GameSettingsManager.Instance.GetCollectionByItemName(tokenName);

        if (HasItem(tokenName) || Collections.Any(x => x.Name == collectionName && x.TradeIns > 0)) return [];

        var collectionSetting = collectionName is null ? null : GameSettingsManager.Instance.GetCollectionByName(collectionName);
        var otherTokens = collectionSetting?.Collectables.Collectables.Where(x => x.Name != tokenName).ToList() ?? [];

        if (collectionSetting is null || !otherTokens.All(x => HasItem(x.Name)))
        {
            AddItem(tokenName);
            return [];
        }

        var removed = otherTokens
            .Select(x => RemoveItem(x.Name))
            .OfType<InventoryItem>()
            .ToList();

        GrantCollectionRewards(collectionSetting.TradeInRewards);
        GetOrCreateCollection(collectionSetting.Name).TradeIn();

        return removed;
    }

    // The 2013 client puts collectable items in their collection instead of the inventory
    public void AddGift(string itemName, int amount = 1)
    {
        var collectionName = GameSettingsManager.Instance.GetItem(itemName)?.Type == "collectable"
            ? GameSettingsManager.Instance.GetCollectionByItemName(itemName)
            : null;

        if (collectionName is null)
        {
            AddItem(itemName, amount);
            return;
        }

        AddItemToCollection(collectionName, itemName, amount);
    }

    public void AddItem(string itemName, int amount = 1, string? storageKey = null, WorldObject? storedObject = null)
    {
        if (storageKey is null)
        {
            if (GameSettingsManager.Instance.GetItem(itemName)?.GetRegenerableResourceAddParams() is { RegenerableResource: "gas", Quantity: { } gas })
            {
                AddGas(gas);
                return;
            }

            if (GameSettingsManager.Instance.GetItem(itemName)?.GetTicketAddParams() is { Theme: { } theme } ticketParams)
            {
                AddTickets(theme, ticketParams.Quantity ?? 0, ticketParams.IgnoreCapacity);
                return;
            }

            switch (GameSettingsManager.Instance.GetItem(itemName)?.GetAddFeatureDataKey())
            {
                case "crafting":
                    AddCraftingPart(itemName, amount);
                    return;
                case "cars":
                    AddCar(itemName, amount);
                    return;
                case "cityAtNight":
                    AddCityLights(amount);
                    return;
            }

            var inventoryLimit = GameSettingsManager.Instance.GetItem(itemName)?.InventoryLimit ?? 0;

            if (inventoryLimit > 0)
            {
                var currentAmount = CountInventoryItem(itemName);

                if (currentAmount >= inventoryLimit)
                {
                    StaticLogger.Current.LogDebug("Inventory limit {InventoryLimit} reached for {ItemName}", inventoryLimit, itemName);
                    return;
                }

                amount = Math.Min(amount, inventoryLimit - currentAmount);
            }
        }
        else
        {
            itemName = GetStorageItemName(itemName);
        }

        var item = InventoryItems.FirstOrDefault(x => x.Name == itemName && x.StorageType == storageKey);

        if (item is null || storedObject is not null)
        {
            InventoryItems.Add(new InventoryItem(itemName, amount, storageKey, storedObject));
        }
        else
        {
            item.AddAmount(amount);
        }
    }

    public InventoryItem? RemoveItem(string itemName, int amount = 1)
    {
        var item = InventoryItems.FirstOrDefault(x => x.Name == itemName && x.StorageType is null);

        if (item is null)
            throw new Exception($"Item not found in player inventory {itemName}");

        if (item.Amount < amount)
            throw new Exception($"Not enough items {itemName}");

        item.RemoveAmount(amount);

        if (item.Amount <= 0)
        {
            InventoryItems.Remove(item);
            return item;
        }

        return null;
    }

    public void BuyStatusGate(WorldObject obj, GatesItem gate)
    {
        var keys = gate.Keys.Where(x => x is not null).Select(x => x!).ToList();
        var totalAmount = keys.Sum(x => x.Amount);
        var corpBusinessCount = keys.Any(x => x.Name == "corpBusinessCount") ? CountCorporationBusinesses(obj) : 0;
        var currentAmount = keys.Sum(x => x.Name == "corpBusinessCount" ? (obj.BoughtBusinessCount ?? 0) + corpBusinessCount : obj.GetStatusGateKeyValue(x.Name));

        PayRemainingGate(gate, currentAmount, totalAmount);

        foreach (var key in keys)
        {
            if (key.Name == "corpBusinessCount")
            {
                obj.CompleteCorpBusinessCount(key.Amount, corpBusinessCount);
            }
            else
            {
                obj.CompleteStatusGateKey(key.Name, key.Amount);
            }
        }
    }

    private void PayRemainingGate(GatesItem gate, int currentAmount, int totalAmount)
    {
        if (gate.CashCost <= 0 || totalAmount <= 0 || currentAmount >= totalAmount)
        {
            return;
        }

        var progress = 1 - (double)(totalAmount - currentAmount) / totalAmount;
        
        RemoveCash(Math.Max((int)Math.Floor((1 - progress) * gate.CashCost), 1));
    }

    public void BuyResourceGate(WorldObject obj, GatesItem gate)
    {
        if (obj.BoughtGateName == gate.Name)
        {
            return;
        }

        var keys = gate.Keys.OfType<GateKey>().ToList();

        PayRemainingGate(gate, keys.Sum(x => Math.Min(GetResource(x.Name), x.Amount)), keys.Sum(x => x.Amount));
        
        obj.SetGateBought(gate.Name!);
    }

    public bool HasGateKeys(WorldObject obj, GameItem gameItem, string gateName)
    {
        var gate = gameItem.GetGates().FirstOrDefault(x => x.Name == gateName) ?? throw new Exception($"Can't find gate {gateName} for {gameItem.Name}");

        if (IsGateValidatorUnlocked(gate))
        {
            return true;
        }

        var keys = gate.Keys.OfType<GateKey>();

        return gate.Type switch
        {
            "composite" => keys.All(x => HasGateKeys(obj, gameItem, x.Name)),
            "status" => keys.All(x => obj.GetStatusGateKeyValue(x.Name) >= x.Amount),
            "resource" => obj.BoughtGateName == gate.Name || keys.All(x => GetResource(x.Name) >= x.Amount),
            null or "" or "inventory" or "upgrade_inventory" or "crinventory" => HasInventoryGateKeys(gameItem.Name, gateName),
            _ => throw new Exception($"Gate type {gate.Type} is not supported")
        };
    }

    public List<InventoryItem> ConsumeInventoryGate(GameItem buildingItem, string gateName)
    {
        var removed = new List<InventoryItem>();

        if (IsGateValidatorUnlocked(buildingItem.GetGates().FirstOrDefault(x => x.Name == gateName)))
        {
            return removed;
        }

        foreach (var key in buildingItem.GetInventoryGateKeys(gateName))
        {
            if (key.KeepOnComplete) continue;

            var owned = CountInventoryItem(key.Name);

            if (owned < key.Amount) throw new Exception($"Not enough item {key.Name} to upgrade building");

            var removeItem = RemoveItem(key.Name, key.RemoveAllOnComplete ? owned : key.Amount);

            if (removeItem is not null)
                removed.Add(removeItem);
        }

        return removed;
    }

    public int CountInventoryItems()
    {
        return InventoryItems.Where(x => x.StorageType is null).Sum(x => x.Amount);
    }

    public int CountInventoryItem(string itemName)
    {
        return InventoryItems.Where(x => x.Name == itemName && x.StorageType is null).Sum(x => x.Amount);
    }

    public int CountStorageItemsByType(string type)
    {
        return InventoryItems
            .Where(x => x.StorageType is not null)
            .Where(x => GameSettingsManager.Instance.GetItem(x.Name)?.Type == type)
            .Sum(x => x.Amount);
    }

    public bool HasItem(string itemName)
    {
        return InventoryItems.Any(x => x.StorageType is null && x.Name == itemName && x.Amount > 0);
    }

    public void UpdateTracking()
    {
        LastTrackingTimestamp = DateTimeOffset.Now;
    }

    public void UpdateSettings(bool musicDisabled, bool sfxDisabled, bool graphicsLowQuality)
    {
        MusicDisabled = musicDisabled;
        SfxDisabled = sfxDisabled;
        GraphicsLowQuality = graphicsLowQuality;
    }

    public void SetTimestamps(IEnumerable<string> names, long time)
    {
        foreach (var name in names.Distinct())
        {
            var timestamp = Timestamps.FirstOrDefault(x => x.Name == name);

            if (timestamp is null)
            {
                Timestamps.Add(new PlayerTimestamp(name, time));
            }
            else
            {
                timestamp.UpdateTime(time);
            }
        }
    }

    public void SetOnePlusEnergy(bool active)
    {
        if (OnePlusEnergy == active)
        {
            return;
        }

        OnePlusEnergy = active;
        EnergyMax += active ? 1 : -1;
    }

    public int GetEnergyMax()
    {
        return EnergyMax + GetEnergyModifierTotal();
    }

    public int GetEnergyModifierTotal()
    {
        return GetWorld().Objects.Where(o => o.EnergyModifier > 0).Sum(o => o.EnergyModifier);
    }

    private Energy CalculateCurrentEnergy()
    {
        var maxEnergy = GetEnergyMax();
        var currentTime = ServerUtils.GetCurrentTime();
        double elapsedTime = currentTime - TimeBeforeNextEnergy;
        var timeToRegen = GameSettingsManager.Instance.GetSettings().EnergyRegenerationSeconds * 1000;
        double toRecover = 0;

        var boostedTime = Math.Min(currentTime, FastEnergyEndsAt * 1000) - TimeBeforeNextEnergy;

        if (boostedTime > 0 && GameSettingsManager.Instance.GetItemByTimedType(TimedItemType.FastEnergy.ToDescriptionString())?.EnergyRegeneration is { } fastRegenSeconds)
        {
            var fastTimeToRegen = fastRegenSeconds * 1000d;

            toRecover = Math.Floor(boostedTime / fastTimeToRegen);
            elapsedTime -= toRecover * fastTimeToRegen;

            if (IsFastEnergyActive())
            {
                timeToRegen = fastTimeToRegen;
            }
        }

        toRecover += Math.Floor(elapsedTime / timeToRegen);
        var currentNewEnergy = Math.Min(Energy + (int)toRecover, maxEnergy);
        var timeSinceLastRegen = elapsedTime % timeToRegen;
        var timeUntilNextRegen = timeToRegen - timeSinceLastRegen;

        if (timeSinceLastRegen < 0)
        {
            currentNewEnergy = maxEnergy;
            timeSinceLastRegen = 0;
        }

        return new Energy(currentNewEnergy, timeToRegen, timeUntilNextRegen, timeSinceLastRegen);
    }

    public void RemoveEnergy(int amount)
    {
        var currentEnergy = CalculateCurrentEnergy();
        
        var availableEnergy = Math.Max(Energy, currentEnergy.CurrentNewEnergy);
        
        var maxEnergy = GetEnergyMax();

        if (availableEnergy < amount)
        {
            throw new DomainException(GameErrorType.ForceReload, $"Not enough energy: {availableEnergy}/{maxEnergy} (stored {Energy}, modifiers {GetEnergyModifierTotal()}), cost {amount}");
        }
        var wasAtMax = availableEnergy >= maxEnergy;

        Energy = availableEnergy - amount;

        if (wasAtMax && Energy < maxEnergy)
        {
            TimeBeforeNextEnergy = ServerUtils.GetCurrentTime();
        }
        else if (Energy < maxEnergy)
        {
            TimeBeforeNextEnergy = ServerUtils.GetCurrentTime() - (long)currentEnergy.TimeSinceLastRegen;
        }
    }

    public void UpdateEnergy()
    {
        var currentEnergy = CalculateCurrentEnergy();

        if (Energy >= GetEnergyMax())
        {
            TimeBeforeNextEnergy = ServerUtils.GetCurrentTime();
        }
        else
        {
            StaticLogger.Current.LogDebug("Current player energy {Energy}/{EnergyMax}", Energy, EnergyMax);
            StaticLogger.Current.LogDebug("Updating energy for player {PlayerId} - Current: {CurrentEnergy}", Id, currentEnergy);

            Energy = currentEnergy.CurrentNewEnergy;
            TimeBeforeNextEnergy = ServerUtils.GetCurrentTime() - (long)currentEnergy.TimeSinceLastRegen;
        }
    }

    public void BuyEnergy(GameItem item, bool isGift)
    {
        if (item.EnergyRewards is null) throw new Exception($"Game item {item.Name} doesn't have energy reward");

        if (isGift)
        {
            RemoveItem(item.Name);
        }
        else if (item.Cost > 0)
        {
            RemoveCoins(item.Cost.Value);
        }
        else if (item.Cash > 0)
        {
            RemoveCash(item.Cash.Value);
        }

        AddEnergy(item.EnergyRewards.Value);
    }

    public void AddEnergy(int amount)
    {
        StaticLogger.Current.LogDebug("Adding {Amount} energy to player {PlayerId}", amount, Id);

        var currentEnergy = CalculateCurrentEnergy();

        Energy = Math.Max(Energy, currentEnergy.CurrentNewEnergy) + amount;

        StaticLogger.Current.LogDebug("New energy after addition: {NewEnergy}", Energy);

        if (Energy >= GetEnergyMax())
        {
            TimeBeforeNextEnergy = ServerUtils.GetCurrentTime();
        }
        else
        {
            TimeBeforeNextEnergy = ServerUtils.GetCurrentTime() - (long)currentEnergy.TimeSinceLastRegen;
        }
    }

    public int GetLastCheckEnergyTimestamp()
    {
        if (Energy >= GetEnergyMax())
            return (int)ServerUtils.GetCurrentTimeSeconds();

        var currentEnergy = CalculateCurrentEnergy();

        var currentTimeSeconds = (int)ServerUtils.GetCurrentTimeSeconds();
        var timeSinceLastRegenSeconds = (int)(currentEnergy.TimeSinceLastRegen / 1000);

        return currentTimeSeconds - timeSinceLastRegenSeconds;
    }

    public void SetGold(int amount) => Gold = amount;
    public void SetCash(int amount) => Cash = amount;
    public void SetGoods(int amount) => Goods = amount;
    public void SetPremiumGoods(int amount) => PremiumGoods = amount;
    public void SetEnergy(int amount) => Energy = amount;

    public void UpdateProgression(int level, int xp)
    {
        SetLevel(level);
        Xp = xp;
    }

    public void UpdateSocialProgression(int socialLevel, int socialXp)
    {
        SocialLevel = socialLevel;
        SocialXp = socialXp;
    }

    public void SetXp(int xp)
    {
        Xp = xp;
        ComputeLevel();
    }

    public void SetLevel(int level)
    {
        Level = level;

        var levelData = GameSettingsManager.Instance.GetLevels().FirstOrDefault(x => x.Num == level);

        if (levelData is not null)
        {
            EnergyMax = levelData.EnergyMax;
            Xp = Math.Max(Xp, levelData.RequiredXp);
        }
    }

    public void RemoveCash(int amount)
    {
        if (amount > Cash) throw new DomainException(GameErrorType.NotEnoughMoney);

        Cash -= amount;
    }

    public void AddXp(int xp)
    {
        Xp += xp;

        ComputeLevel();
    }

    private void ComputeLevel()
    {
        var reachedLevel = GameSettingsManager.Instance.GetLevels()
            .Where(x => Xp >= x.RequiredXp)
            .MaxBy(x => x.Num);

        if (reachedLevel is null || reachedLevel.Num <= Level) return;

        var levelsGained = reachedLevel.Num - Level;

        // TODO: Add heldEnergy
        EnergyMax = Math.Max(EnergyMax, reachedLevel.EnergyMax);
        Energy = Math.Max(Energy, GetEnergyMax());
        Level = reachedLevel.Num;
        TimeBeforeNextEnergy = ServerUtils.GetCurrentTime();
        AddCash(GameSettingsManager.Instance.GetSettings().CashGainedPerLevel * levelsGained);

        UpdateEnergy();
        HandleQuestsProgress("gainLevels", amount: levelsGained);
    }

    public void CompleteTutorial()
    {
        IsNew = false;
        FirstDay = false;
        SetFlag("completed_tutorial", 1);
    }

    public void CompleteBridge()
    {
        SetFlag("completed_bridge", 1);
    }

    public void ActivateEnergyModifierBar()
    {
        SetFlag("show_energy_modifier", 1);
    }

    private void ComputeSocialLevel()
    {
        foreach (var item in GameSettingsManager.Instance.GetSocialLevels())
        {
            if (SocialXp < item.RequiredXp) continue;

            var level = item.Num;

            if (level <= SocialLevel) continue;

            SocialLevel = level;

            AddGoods(item.Reward);

            break;
        }
    }

    public void AddSocialXp(int amount)
    {
        SocialXp += amount;

        ComputeSocialLevel();
    }

    public void AddCoins(int amount)
    {
        Gold += amount;
    }

    public void BuyCoinsForCash(int cash)
    {
        RemoveCash(cash);
        AddCoins(cash * GameSettingsManager.Instance.GetSettings().CoinsForCash);
    }

    public void RemoveCoins(int amount)
    {
        if (Gold < amount) throw new DomainException(GameErrorType.NotEnoughMoney);

        Gold -= amount;
    }

    public void RemoveGoods(int amount)
    {
        if (Goods < amount) throw new DomainException(GameErrorType.NotEnoughMoney);
        
        Goods -= amount;
    }

    public void RemovePremiumGoods(int amount)
    {
        PremiumGoods -= amount;
    }

    public void AddGoods(int amount)
    {
        Goods += amount;
    }

    public void AddPremiumGoods(int amount)
    {
        PremiumGoods += amount;
    }

    public void AddCash(int cash)
    {
        Cash += cash;
    }

    public void PayContract(GameItem contract)
    {
        if (contract.Type == "factory_textile_contract")
        {
            RemoveGoods(contract.Goods ?? 0);
            return;
        }

        if (contract.Cash > 0)
        {
            RemoveCash(contract.Cash.Value);
            return;
        }

        if (contract.Cost > 0)
            RemoveCoins(contract.Cost.Value);
    }

    // PlantContractMechanic::plant
    public void PlantMechanicContract(WorldObject obj, GameItem buildingItem, GameItem contract)
    {
        // MapResource::canPlantContract
        if (contract.ContractPlaceableOn is null || !buildingItem.HasKeyword(contract.ContractPlaceableOn)) throw new Exception($"Can't plant {contract.Name} on {obj.ItemName}");

        var costMultiplier = Math.Max(buildingItem.GetAnyDataDouble("contractPlantCostMultiplier", 1), 1);

        if (contract.Cash > 0)
        {
            RemoveCash((int)(contract.Cash.Value * costMultiplier));
        }
        else if (contract.InventoryItemCost is not null)
        {
            RemoveItem(contract.InventoryItemCost.ItemName, contract.InventoryItemCost.Amount);
        }
        else if (contract.Cost > 0)
        {
            RemoveCoins((int)(contract.Cost.Value * costMultiplier));
        }
        else if ((contract.CommodityRequired > 0 ? contract.CommodityRequired : contract.Goods) is > 0 and var goodsCost)
        {
            RemoveGoods((int)(goodsCost * costMultiplier));
        }
        else if (contract.Energy > 0)
        {
            RemoveEnergy(contract.Energy.Value);
        }
        else
        {
            throw new Exception($"Plant cost of {contract.Name} is not supported");
        }

        obj.PlantMechanicContract(contract.Name);
    }

    // InstaReadyContractMechanic::makeReady
    public void InstaReadyMechanicContract(WorldObject obj, GameItem buildingItem)
    {
        var costMultiplier = buildingItem.GetAnyDataDouble("contractInstaReadyCostMultiplier", 1);

        RemoveCash(obj.GetMechanicContractInstaReadyCost(costMultiplier));

        obj.SetFullGrown();
    }

    public void ClearMechanicContract(WorldObject obj, GameItem contract, MechanicItem mechanic)
    {
        switch (mechanic.CustomRefundStats)
        {
            case null:
                AddCoins((int)((contract.Cost ?? 0) * GameSettingsManager.Instance.GetSettings().WitherRefundMultiplier));
                break;
            case "goods":
                AddGoods((int)((contract.Goods ?? 0) * mechanic.CustomRefundPercent / 100));
                break;
            default:
                throw new Exception($"Contract refund {mechanic.CustomRefundStats} is not supported");
        }

        obj.Plow();
    }

    // HarvestContractMechanic::processHarvest
    public string HarvestMechanicContract(WorldObject obj, GameItem buildingItem, MechanicItem mechanic, string? modifiersName = null)
    {
        if (obj.ContractName is null || !obj.HasGrown()) throw new Exception($"Contract of {obj.ItemName} is not ready to harvest");

        var contractName = obj.ContractName;
        var goodsMultiplier = mechanic.PayoutMultipliers?.Contains("goods") == true ? 1 + (buildingItem.HarvestMultiplier ?? 0) / 100.0 : 1;

        // MechanicMapResource::harvestingDefinition
        var harvestingItem = buildingItem.HarvestMechanicData is not null
            ? GameSettingsManager.Instance.GetItem(contractName) ?? throw new Exception($"Can't find game item for {contractName}")
            : buildingItem;

        CollectDoobersRewards(contractName,
            modifiersName: modifiersName,
            coinMultiplier: GetMasteryBonusMultiplier(harvestingItem, "coinYield"),
            premiumGoodsMultiplier: GetMasteryBonusMultiplier(harvestingItem, "premium_goods"),
            goodsMultiplier: goodsMultiplier * GetMasteryBonusMultiplier(harvestingItem, "goods"),
            xpMultiplier: GetMasteryBonusMultiplier(harvestingItem, "XP"),
            energyMultiplier: GetMasteryBonusMultiplier(harvestingItem, "energy"));

        if (mechanic.BonusTable is not null)
        {
            for (var i = 0; i < obj.Travelers.Count; i++)
            {
                CollectDoobersRewards(contractName, modifiersName: mechanic.BonusTable);
            }
        }

        if (GameSettingsManager.Instance.GetItem(contractName)?.HasMasteries() == true)
        {
            IncrementMastery(contractName, mechanic.Mastery ?? 1);
        }

        obj.Plow();

        return contractName;
    }

    public bool HasSeenFlag(string flag)
    {
        return SeenFlags.Any(x => x.Key == flag);
    }

    public void SetSeenFlag(string flag)
    {
        var seenFlag = SeenFlags.FirstOrDefault(x => x.Key == flag);

        if (seenFlag is null)
        {
            SeenFlags.Add(new SeenFlag(flag));
        }
        else if (seenFlag.Value == 0)
        {
            seenFlag.Value = null;
        }
    }

    public void SetSeenFlagInt(string flag, int? value)
    {
        var seenFlag = SeenFlags.FirstOrDefault(x => x.Key == flag);

        if (seenFlag is null)
        {
            SeenFlags.Add(new SeenFlag(flag, value));
        }
        else
        {
            seenFlag.Value = value;
        }
    }

    public void IncrementSeenFlag(string flag)
    {
        var seenFlag = SeenFlags.FirstOrDefault(x => x.Key == flag);

        SetSeenFlagInt(flag, seenFlag is null ? 1 : (seenFlag.Value ?? 1) + 1);
    }

    public bool GiveCoupon(string name, int? worldFlatId = null)
    {
        if (Coupons.Any(x => x.WorldFlatId == worldFlatId && x.Name == name)) return false;

        Coupons.Add(new Coupon(name, worldFlatId));

        return true;
    }

    public void AddToWishlist(string itemName, int wishlistSize)
    {
        if (Wishlist.Any(x => x.ItemName == itemName))
        {
            return;
        }

        if (Wishlist.Count >= wishlistSize)
        {
            throw new DomainException(GameErrorType.InvalidState);
        }

        Wishlist.Add(new WishlistItem(itemName));
    }

    public void RemoveFromWishlist(string itemName)
    {
        Wishlist.RemoveAll(x => x.ItemName == itemName);
    }

    public bool HasCoupon(string name)
    {
        return Coupons.Any(x => x.WorldFlatId is null && x.Name == name);
    }

    // CouponGate::takeKeys
    public List<Coupon> UseCouponGate(GameItem buildingItem, string gateName)
    {
        var gate = buildingItem.GetGates().FirstOrDefault(x => x.Name == gateName && x.Type == "coupon");

        if (gate is null || gate.Sticky) return [];

        var used = gate.Keys
            .Where(x => x is not null)
            .Select(key => Coupons.FirstOrDefault(x => x.WorldFlatId is null && x.Name == key!.Name) ?? throw new Exception($"Missing coupon {key!.Name}"))
            .ToList();

        Coupons.RemoveAll(used.Contains);

        return used;
    }

    public void BuyCouponGate(string itemName, string gateName)
    {
        var gate = GameSettingsManager.Instance.GetItem(itemName)?.GetGates().FirstOrDefault(x => x.Name == gateName && x.Type == "coupon") ?? throw new DomainException(GameErrorType.InvalidData, $"Unknown coupon gate {gateName} on {itemName}");

        if (gate.CashCost <= 0)
        {
            throw new DomainException(GameErrorType.InvalidData, $"Coupon gate {gateName} on {itemName} can't be bought");
        }

        var keys = gate.Keys.Where(x => x is not null).Select(x => x!.Name).ToList();
        var missing = keys.Where(x => !HasCoupon(x)).ToList();

        RemoveCash(gate.CashCost - gate.CashCost / keys.Count * (keys.Count - missing.Count));

        foreach (var coupon in missing)
        {
            GiveCoupon(coupon);
        }
    }

    // InventoryGate::checkForKeys
    public bool HasInventoryGateKeys(string itemName, string gateName)
    {
        var gate = GameSettingsManager.Instance.GetItem(itemName)?.GetGates().FirstOrDefault(x => x.Name == gateName);

        if (gate is null) return false;

        return gate.Keys
            .Where(x => x is not null)
            .All(key => CountInventoryItem(key!.Name) >= GameSettingsManager.Instance.GetGateTunedAmount(gate.DynamicTuning, "inventory", Level, key.Amount));
    }

    public void SetFlag(string name, int value)
    {
        var flag = Flags.FirstOrDefault(x => x.Name == name);

        if (flag is null)
            Flags.Add(new Flag(name, value));
        else
            flag.SetValue(value);
    }

    private void IncrementRollCounter()
    {
        RollCounter++;
    }

    private int RollFeature(string feature, int min, int max)
    {
        var counter = FeatureRollCounters.FirstOrDefault(x => x.Feature == feature);

        if (counter is null)
        {
            counter = new FeatureRollCounter(feature, 0);
            FeatureRollCounters.Add(counter);
        }

        counter.Increment();

        return SecureRand.GenerateRand(min, max, counter.Count, Snuid.ToString(), feature);
    }
    
    public string RollUpgradeItemName(WorldObject obj)
    {
        if (obj.UpgradeItemName is not null) return obj.UpgradeItemName;

        var upgrade = GameSettingsManager.Instance.GetItem(obj.ItemName)?.Upgrade;

        if (upgrade is not { MysteryCollectionManager: not null, LootTableBaseName: not null })
            throw new DomainException(GameErrorType.InvalidState);

        var group = GetWorld().GetMysteryCollectionUpgradeGroup(upgrade.MysteryCollectionManager);

        var lootTable = GameSettingsManager.Instance.GetLootTable($"{upgrade.LootTableBaseName}_{group}") ?? throw new DomainException(GameErrorType.InvalidData);

        var upgradeItemName = lootTable.GetItemNameForRoll(RollFeature("lootTables", 0, 1000));

        obj.SetUpgradeItemName(upgradeItemName);

        return upgradeItemName;
    }

    public List<InventoryItem> BuyLootTableRoll(string lootTableName)
    {
        var lootTable = GameSettingsManager.Instance.GetLootTable(lootTableName) ?? throw new DomainException(GameErrorType.InvalidData, $"Can't find loot table {lootTableName}");

        var cost = lootTable.BaseItemForCost is null ? 0 : GameSettingsManager.Instance.GetItem(lootTable.BaseItemForCost)?.Cash ?? 0;

        if (cost <= 0)
        {
            throw new DomainException(GameErrorType.InvalidData, $"Loot table {lootTableName} can't be bought");
        }

        RemoveCash(cost);

        var loot = lootTable.GetItemForRoll(RollFeature("lootTables", 0, 1000));

        if (loot.Handler != "addLootToInventory")
        {
            throw new DomainException(GameErrorType.InvalidData, $"Unsupported loot handler {loot.Handler}");
        }

        AddItem(loot.ItemName, loot.Amount);

        return OnMysteryCollectibleAdd(loot.ItemName);
    }

    public void BuyFranchiseUnlock()
    {
        RemoveCash(GameSettingsManager.Instance.GetSettings().FranchiseUnlockCost);
        FranchiseUnlocksPurchased++;
    }

    public VisitorHelpOrder? RedeemVisitorHelpTarget(string senderId, int targetId)
    {
        var order = VisitorHelpOrders.FirstOrDefault(x => x.SenderId == senderId && x.HelpTargets.Contains(targetId))
                    ?? throw new Exception($"Can't find help order of {senderId} on building {targetId}");

        order.RemoveTarget(targetId);

        if (order.HelpTargets.Length > 0) return null;

        VisitorHelpOrders.Remove(order);

        return order;
    }

    public void IncrementExpansionsPurchased()
    {
        ExpansionsPurchased++;
    }

    public void UpdatePopulationOnExpansion(int otherWorldsPopulation)
    {
        var world = GetWorld();

        if (world.Type == WorldType.Downtown) return;

        PopulationObservedOnLastExpansion = Math.Max(PopulationObservedOnLastExpansion, world.Population + otherWorldsPopulation);
    }

    public void SetWeatherEffectDisabled(bool disabled)
    {
        WeatherEffectDisabled = disabled;
    }

    public void SetNightMode(bool active)
    {
        NightModeActive = active;

        if (active)
        {
            HandleQuestsProgress("isNight");
        }
    }

    public void RemoveFranchiseLocation(string friendSnuid, int worldFlatId)
    {
        foreach (var franchise in Franchises)
        {
            var location = franchise.Locations.FirstOrDefault(l => l.Uid == friendSnuid && l.ObjectId == $"{worldFlatId}");

            if (location is null) continue;

            franchise.Locations.Remove(location);

            if (franchise.Locations.Count == 0)
                Franchises.Remove(franchise);

            return;
        }
    }

    private bool HasCompletedOrTradedInCollection(string collectionName)
    {
        var collectionSetting = GameSettingsManager.Instance.GetCollectionByName(collectionName);

        if (collectionSetting is null) return false;
        if (HasCompletedCollection(collectionSetting)) return true;

        return Collections.Any(x => x.Name == collectionName && x.Completed > 0);
    }

    private bool HasCompletedCollection(CollectionSetting targetCollection)
    {
        var collection = Collections.FirstOrDefault(x => x.Name == targetCollection.Name);

        if (collection is null) return false;

        var itemsToComplete = targetCollection.Collectables.Collectables.Count;
        var currentItems = 0;

        foreach (var items in targetCollection.Collectables.Collectables)
        {
            var userItem = collection.Items.FirstOrDefault(x => x.Name == items.Name);

            if (userItem is null) return false;
            if (userItem.Amount < 1) return false;

            currentItems++;
        }

        return itemsToComplete == currentItems;
    }

    public List<CollectionItem> CompleteCollection(CollectionSetting targetCollection)
    {
        if (!HasCompletedCollection(targetCollection)) return [];

        var collection = Collections.FirstOrDefault(x => x.Name == targetCollection.Name);

        if (collection is null) return [];

        var toRemove = new List<CollectionItem>();

        foreach (var items in targetCollection.Collectables.Collectables)
        {
            var removedItem = collection.RemoveItem(items.Name);

            if (removedItem is not null)
                toRemove.Add(removedItem);
        }

        GrantCollectionRewards(targetCollection.TradeInRewards);

        collection.Complete();
        
        return toRemove;
    }

    private void GrantCollectionRewards(TradeInRewards rewards)
    {
        foreach (var (type, reward) in rewards.Rewards)
        {
            switch (type)
            {
                case "xp":
                    AddXp(reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    StaticLogger.Current.LogDebug("Added xp {XpAmount}", reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    break;
                case "coin":
                    AddCoins(reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    StaticLogger.Current.LogDebug("Added coins {CoinAmount}", reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    break;
                case "goods":
                    AddGoods(reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    StaticLogger.Current.LogDebug("Added goods {GoodsAmount}", reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    break;
                case "premium_goods":
                    AddPremiumGoods(reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    StaticLogger.Current.LogDebug("Added premium goods {GoodsAmount}", reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    break;
                case "energy":
                    AddEnergy(reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    StaticLogger.Current.LogDebug("Added energy {EnergyAmount}", reward.Sum(x => int.Parse(x.Amount ?? "0")));
                    break;
                case "item":
                    foreach (var item in reward)
                    {
                        AddItem(item.Name!);
                        StaticLogger.Current.LogDebug("Added item {ItemName}", item.Name);
                    }

                    break;
            }
        }
    }

    public int CountCollectableByName(string itemName)
    {
        return Collections.Sum(x => x.Items.Where(y => y.Name == itemName).Sum(y => y.Amount));
    }

    public bool HasLicense(string licenseName)
    {
        return Licenses.Any(x => x.Name == licenseName);
    }

    public void AddLicense(string licenseName)
    {
        var license = Licenses.FirstOrDefault(x => x.Name == licenseName);

        if (license is null)
            Licenses.Add(new LicenseItem(licenseName, 1));
        else
            license.Add(1);
    }

    public LicenseItem? DeleteLicense(string licenseName)
    {
        var license = Licenses.FirstOrDefault(x => x.Name == licenseName);

        if (license is null) return null;

        Licenses.Remove(license);
        return license;
    }

    public void UpdateFranchiseName(string franchiseType, string franchiseName)
    {
        var franchise = Franchises.FirstOrDefault(x => x.FranchiseType == franchiseType);

        if (franchise is null)
        {
            franchise = new Franchise(franchiseType, franchiseName);

            Franchises.Add(franchise);
        }

        franchise.SetFranchiseName(franchiseName);
    }

    public int CountOpenFranchiseLocations(string[]? franchiseTypes)
    {
        var franchises = franchiseTypes is null
            ? Franchises
            : Franchises.Where(x => franchiseTypes.Contains(x.FranchiseType));

        return franchises.Sum(x => x.Locations.Count(location => location.IsOpen()));
    }

    public void GrantCitySamHeadquarters()
    {
        foreach (var franchise in Franchises.Where(x => x.HasCitySamLocation()))
        {
            var hqName = GameSettingsManager.Instance.GetItem(franchise.FranchiseType)?.HeadquartersName;

            if (hqName is null || HasItem(hqName)) continue;

            AddItem(hqName);
        }
    }

    public void AddLotOrder(LotOrder lotOrder)
    {
        LotOrders.Add(lotOrder);
    }

    public LotOrder? FindLotOrder(int preferredLotId)
    {
        return LotOrders.FirstOrDefault(x => x.LotId == preferredLotId) ?? LotOrders.FirstOrDefault();
    }

    // TLotOrderPlace: coins first, cash only when the item has no coin cost
    public void PayLotOrder(GameItem item)
    {
        if (item.Cost > 0)
        {
            RemoveCoins(item.Cost.Value);
        }
        else if (item.Cash > 0)
        {
            RemoveCash(item.Cash.Value);
        }
    }

    // LotManager::cancel always refunds the coin cost
    public void RefundLotOrder(GameItem item)
    {
        AddCoins(item.Cost ?? 0);
    }

    public void AddVisitorHelpOrder(VisitorHelpOrder order)
    {
        VisitorHelpOrders.Add(order);
    }

    public int GetExpansionTier()
    {
        var world = GetWorld();
        var lastTier = world.LastExpansionTier == 0 && world.Type != WorldType.Downtown ? ExpansionsPurchased : world.LastExpansionTier;

        return Math.Min(ExpansionsPurchased + 1, lastTier + GameSettingsManager.Instance.GetSettings().ExpansionDeltaMax);
    }

    public int GetRequiredExpansionPermits(int tier)
    {
        var isDowntown = GetWorld().Type == WorldType.Downtown;
        var expansions = GameSettingsManager.Instance.GetExpansions(isDowntown ? "appraisal_downtown" : "population");
        var rowCount = isDowntown ? Math.Min(60, expansions.Count) : expansions.Count;

        return expansions[Math.Min(tier, rowCount) - 1].Permits;
    }

    public int GetMasteryLevel(string itemName)
    {
        return Masteries.FirstOrDefault(x => x.ItemName == itemName)?.Level ?? 0;
    }

    public void BuyMasteryGate(string itemName, GatesItem gate)
    {
        var flag = $"buyout_{itemName}_{gate.Name}";

        if (HasSeenFlag(flag)) return;

        RemoveCash(GetMasteryGateCost(gate));
        SetSeenFlag(flag);
    }

    private int GetMasteryGateCost(GatesItem gate)
    {
        if (gate.Name != "mastery_crop") return gate.CashCost;

        var cost = gate.CashCost;

        foreach (var key in gate.Keys.OfType<GateKey>())
        {
            var total = GameSettingsManager.Instance.GetItem(key.Name)?.MasteryItems.ElementAtOrDefault(gate.MasteryLevel)?.RequiredCount ?? 0;
            var remaining = total - (Masteries.FirstOrDefault(x => x.ItemName == key.Name)?.Count ?? 0);

            if (remaining <= 0) return 0;

            cost = Math.Min(cost, (int)Math.Floor((double)remaining / total * gate.CashCost));
        }

        return Math.Max(cost, 1);
    }

    // Player::isEligibleForMastery
    private bool IsEligibleForMastery(GameItem item)
    {
        return item.Type switch
        {
            "plot_contract" => Level >= GameSettingsManager.Instance.GetSettings().MasteryRequiredLevel,
            "airplane_contract" or "space_shuttle_contract" or "sailboat_contract" => true,
            _ => false
        };
    }

    // MasteryBonus::init + ItemBonus::getBonusModifier
    public double GetMasteryBonusMultiplier(GameItem harvestingItem, string field)
    {
        var levelBonus = IsEligibleForMastery(harvestingItem)
            ? harvestingItem.MasteryItems.ElementAtOrDefault(GetMasteryLevel(harvestingItem.Name))?.BonusMultiplier ?? 0
            : 0;

        var percent = harvestingItem.HarvestBonuses?.Bonuses
            .Where(x => x.Name == "masteryBonus" && x.Field == field)
            .Sum(x => x.PercentModifier + levelBonus) ?? 0;

        return 1 + percent / 100.0;
    }

    public void IncrementMastery(string itemName, int amount = 1)
    {
        var mastery = Masteries.FirstOrDefault(x => x.ItemName == itemName);

        if (mastery is null)
        {
            mastery = new Mastery(itemName);
            Masteries.Add(mastery);
        }

        mastery.AddCount(amount);

        var gameItem = GameSettingsManager.Instance.GetItem(itemName);

        if (gameItem is null) return;

        var previousLevel = mastery.Level;
        
        mastery.LevelUp(gameItem.MasteryItems.Where(x => x.RequiredCount <= mastery.Count).Max(x => x.Level) ?? 0);

        if (mastery.Level <= previousLevel)
        {
            return;
        }

        var rewards = gameItem.MasteryItems.FirstOrDefault(x => x.Level == mastery.Level)?.Rewards ?? [];

        foreach (var reward in rewards.Where(x => x.Type == "item"))
        {
            AddGift(reward.Value);
        }
    }

    public Franchise GetFranchise(string franchiseType)
    {
        return Franchises.FirstOrDefault(x => x.FranchiseType == franchiseType) ?? throw new DomainException(GameErrorType.InvalidData, $"Can't find franchise with type {franchiseType}");
    }

    public void CollectFranchisesDailyBonus(string franchiseType)
    {
        var franchise = GetFranchise(franchiseType);

        // TODO: Implement bonus based on index 1 => 25 coins, 2 => 50 coins ...
        var baseBonus = GameSettingsManager.Instance.GetSettings().Franchise1DailyBonus;

        var currentTime = ServerUtils.GetCurrentTimeSeconds();

        // TODO: Add server check
        franchise.TimeLastCollected = currentTime;

        AddCoins(baseBonus * franchise.Locations.Count);
    }

    public bool IsSamantha()
    {
        return Snuid == -1;
    }

    public void SetWorld(World world)
    {
        if (!IsSamantha())
            throw new Exception("SetWorld is only accessible to Samantha's city");

        Worlds.RemoveAll(x => x.Type == world.Type);
        Worlds.Add(world);
    }

    public World GetWorld()
    {
        return Worlds.FirstOrDefault(x => x.Type == LastPlayedWorldType)
               ?? throw new Exception($"GetWorld called but world {LastPlayedWorldType} is not loaded");
    }

    public void ToggleWorldTheme(string themeName, bool enable)
    {
        var item = GameSettingsManager.Instance.GetItem(themeName);

        if (item?.Type != "theme_collection") throw new DomainException(GameErrorType.InvalidData);

        if (!item.IsExpired(ServerUtils.GetCurrentUtcDateTime()))
        {
            if (item.Cost > 0)
                RemoveCoins(item.Cost.Value);
            else if (item.Cash > 0)
                RemoveCash(item.Cash.Value);
        }

        GetWorld().UpdateTheme(themeName, enable);
    }

    public World? GetWorldByType(WorldType type)
    {
        return Worlds.FirstOrDefault(x => x.Type == type);
    }

    public void AddWorld(World world)
    {
        if (Worlds.Any(x => x.Type == world.Type))
            throw new Exception($"Player already owns a world of type {world.Type}");

        Worlds.Add(world);
    }

    public bool IsWorldLoaded()
    {
        var world = Worlds.FirstOrDefault(x => x.Type == LastPlayedWorldType);

        return world != null && world.Objects.Count != 0;
    }

    public List<SocialNetworkUserDto> GetSocialNetworkUserFriendsList(string baseUrl)
    {
        return Friends.Where(f => f.FriendPlayer is not null && !f.FriendPlayer.IsSamantha()).Select(friend => friend.ToSocialNetworkUserDto(baseUrl)).ToList();
    }

    public bool HasFriend(Player friend)
    {
        return Friends.Any(x => x.GetFriend().Id == friend.Id);
    }

    public void SendFriendRequest(Player targetPlayer)
    {
        if (targetPlayer.Id == Id) throw new Exception("You cannot add yourself as a friend");
        if (HasFriend(targetPlayer)) throw new Exception("You are already friends");

        var friendship1 = new Friend(targetPlayer, this, true);
        var friendship2 = new Friend(this, targetPlayer, false);

        targetPlayer.Friends.Add(friendship1);
        Friends.Add(friendship2);
    }

    public void SwitchWorld(WorldType type)
    {
        LastPlayedWorldType = type;
    }

    private int GetResource(string name)
    {
        return name is "goods" or "premium_goods" ? GetGoodsByType(name) : Gold;
    }

    private int GetGoodsByType(string goodType)
    {
        return goodType switch
        {
            "goods" => Goods,
            "premium_goods" => PremiumGoods,
            _ => 0
        };
    }

    private void RemoveGoodByType(string goodType, int amount)
    {
        switch (goodType)
        {
            case "goods":
                RemoveGoods(amount);
                break;
            case "premium_goods":
                RemovePremiumGoods(amount);
                break;
        }
    }

    public void ProcessGoods(GameItem item, string desiredGoodType = "goods")
    {
        var commodityReq = item.CommodityRequired ?? throw new Exception($"Can't supply item {item.Name} without commodity req");
        var accepted = GetAcceptedCommodities(item);

        if (accepted.Count == 0)
        {
            throw new Exception("Can't supply item without commodity");
        }

        if (!accepted.Contains(desiredGoodType))
        {
            desiredGoodType = GetFallbackCommodity(accepted, desiredGoodType, commodityReq) ?? throw new DomainException(GameErrorType.NotEnoughMoney);
        }

        var missing = commodityReq - GetGoodsByType(desiredGoodType);

        if (missing <= 0)
        {
            RemoveGoodByType(desiredGoodType, commodityReq);

            // Only trigger openBusinessByCommodityType if we use 100% of the resource
            HandleQuestsProgress("openBusinessByCommodityType", itemName: desiredGoodType);
            return;
        }

        var fallback = GetFallbackCommodity(accepted, desiredGoodType, missing) ?? throw new DomainException(GameErrorType.NotEnoughMoney);

        if (commodityReq - missing > 0)
        {
            RemoveGoodByType(desiredGoodType, commodityReq - missing);
        }

        RemoveGoodByType(fallback, missing);
    }

    private static List<string> GetAcceptedCommodities(GameItem item)
    {
        var accepted = item.Commodity.Select(x => x.Name).ToList();

        if (accepted.Contains("goods") && !accepted.Contains("premium_goods"))
        {
            accepted.Add("premium_goods");
        }

        return accepted;
    }

    private string? GetFallbackCommodity(List<string> accepted, string desiredGoodType, int amount)
    {
        if (desiredGoodType != "goods" && accepted.Contains("goods") && Goods >= amount)
        {
            return "goods";
        }

        return accepted.FirstOrDefault(x => x != "goods" && x != desiredGoodType && GetGoodsByType(x) >= amount);
    }

    public void GiveUpgradeRewards(List<UpgradeReward> rewards)
    {
        foreach (var reward in rewards)
        {
            switch (reward.Type)
            {
                case "energy":
                    AddEnergy(reward.IntValue);
                    break;
                case "coin":
                    AddCoins(reward.IntValue);
                    break;
                case "itemUnlock":
                    SetSeenFlag(reward.Value);
                    break;
                case "xp":
                    AddXp(reward.IntValue);
                    break;
            }
            
            StaticLogger.Current.LogDebug("Added upgrade reward {Type} {Amount}", reward.Type, reward.Value);
        }
    }
    
    public void VisitWorld(WorldType worldType)
    {
        VisitedWorldType = worldType;
    }

    private bool IsGateValidatorUnlocked(GatesItem? gate)
    {
        return gate?.Validate is { Length: > 0 } validatorName
               && GameSettingsManager.Instance.GetValidator(validatorName) is not null
               && !IsValidatorValid(validatorName, GameSettingsManager.Instance.GetExperiments(), [], ServerUtils.TimeProvider.GetUtcNow());
    }

    private bool IsValidatorValid(string validatorName, Dictionary<string, int> experiments, List<string> ownedItemNames, DateTimeOffset now, string? questName = null)
    {
        return GameSettingsManager.Instance.GetValidator(validatorName)?.IsValid(f => IsValidateFuncValid(f, experiments, ownedItemNames, now, questName)) == true;
    }

    private bool IsValidateFuncValid(ValidateFunc func, Dictionary<string, int> experiments, List<string> ownedItemNames, DateTimeOffset now, string? questName)
    {
        var variant = func.Experiment is null ? 0 : experiments.GetValueOrDefault(func.Experiment);

        return func.Name switch
        {
            "playerRequiredLevel" => Level >= func.Level,
            "isVariantGreaterThan" => variant > func.Variant,
            "isVariantLessThan" => (variant != 0 || func.DiscardZero) && variant < func.Variant,
            "isInSimpleExperiment" => variant == 1,
            "isInVariant" => variant == func.Variant,
            "isNotInVariant" => variant != func.Variant,
            "isNotSunset" => GameSettingsManager.Instance.GetSunset(func.ForTheme ?? string.Empty) is not { } sunset || !sunset.IsSunset(now),
            "isAfterDate" => func.IsAfterDate(now),
            "isBeforeDate" => func.IsBeforeDate(now),
            "isBeforeDateFromRuntime" => func.IsBeforeRuntimeDate(now),
            "checkValidator" => func.Validator is not null && IsValidatorValid(func.Validator, experiments, ownedItemNames, now, questName) == func.IsValueTrue,
            "runtimeVariableGreaterThan" => GameSettingsManager.Instance.GetRuntimeInt(func.ZrtName, func.ZrtPath) > func.ZrtValue,
            "runtimeVariableLessThan" => GameSettingsManager.Instance.GetRuntimeInt(func.ZrtName, func.ZrtPath) < func.ZrtValue,
            "runtimeVariableEquals" => GameSettingsManager.Instance.GetRuntimeInt(func.ZrtName, func.ZrtPath) == func.ZrtValue,
            "playerRequiredCash" => Cash >= GameSettingsManager.Instance.GetRuntimeInt(func.RuntimeVar, defaultValue: 0),
            "isQuestFinished" => IsQuestFinished(func.ForQuest),
            "isQuestGroupExpired" => (func.Quests ?? string.Empty).Split(',').Any(name => Quests.Any(x => x.Name == name && x.QuestType == QuestType.Expired)),
            "isQuestActivated" => (func.ForQuest ?? questName) is { } activatedQuestName && Quests.Any(x => x.Name == activatedQuestName && x.QuestType == QuestType.Active),
            "isQuestNotExpired" =>questName is not null && QuestSettingsManager.Instance.GetItem(questName)?.IsValidationExpired(now) == false,
            "hasObjectAnywhere" => func.ItemName is not null && GameSettingsManager.Instance.GetOrderedUpgradeChainByRoot(func.ItemName).Any(ownedItemNames.Contains),
            "playerHasCoupon" => Coupons.Any(x => x.Name == func.CouponName && x.WorldFlatId is null),
            "storageInRange" => func is { Type: "deco_2", Key: "deco_2" } && GetDecoStorageCapacity() >= func.Min && GetDecoStorageCapacity() <= func.Max,
            "hasFinishedActiveFTUE" => HasFinishedWorldFtue(experiments),
            "earlyUnlock" => CityAtNightEarlyUnlocked == func.IsValueTrue,
            "nightModeAvailable" => NightModeAvailable == func.IsValueTrue,
            "isEarlyUnlocked" => EarlyUnlocks.Any(x => x.Name == func.Feature),
            "checkItemCountUnderCap" => func.Item is not null && CountInventoryItem(func.Item) < func.Cap,
            "itemCountDataEqualToOrMore" => CountPlacedObjects((func.ItemName ?? string.Empty).Split(',')) >= func.Count,
            "returnFalse" => false,
            // TODO: Implement match ups
            "isMatchUpV2Ready" => false,
            // TODO: Implement the leprechaun bridge (cv_stpaddys_2013)
            "hasAvibilePosition" => false,
            // we never sends geoData
            "notInGeoCountry" => true,
            _ => IsUnknownValidateFuncValid(func)
        };
    }

    private int CountPlacedObjects(string[] itemNames)
    {
        return Worlds.SelectMany(x => x.Objects).Count(x => x.StoredInId is null && itemNames.Contains(x.ItemName));
    }

    private static bool IsUnknownValidateFuncValid(ValidateFunc func)
    {
        StaticLogger.Current.LogWarning("Unknown validator function {FuncName} considered invalid", func.Name);

        return false;
    }

    private bool IsQuestFinished(string? questName)
    {
        return Quests.Any(x => x.Name == questName && x.QuestType is QuestType.Completed or QuestType.Expired);
    }

    private List<string> GetOwnedItemNames(List<string> ownedItemNames)
    {
        return ownedItemNames.Concat(InventoryItems.Where(x => x.Amount > 0).Select(x => x.Name)).ToList();
    }

    private bool HasFinishedWorldFtue(Dictionary<string, int> experiments)
    {
        return LastPlayedWorldType switch
        {
            WorldType.Main => Flags.Any(x => x.Name == "completed_tutorial" && x.Value == 1),
            WorldType.Downtown => GetWorld().IsFtueCompleted() || experiments.GetValueOrDefault("cv_merged_population_appraisal") == 3,
            _ => true
        };
    }
}