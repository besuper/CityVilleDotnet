using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public WorldObject(string itemName, BuildingClassType className, string? contractName, bool deleted, int tempId, WorldObjectState state, int direction, double? buildTime, double? plantTime, int x, int y, int z, int worldFlatId)
    {
        ItemName = itemName;
        ClassName = className;
        ContractName = contractName;
        Deleted = deleted;
        TempId = tempId;
        State = state;
        Direction = direction;
        WorldFlatId = worldFlatId;
        BuildTime = buildTime;
        PlantTime = plantTime;
        X = x;
        Y = y;
        Z = z;
        NeverOpened = true;
        IsMoveLocked = className == BuildingClassType.Wilderness;
    }

    public WorldObject()
    {
    }

    public int Id { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public BuildingClassType ClassName { get; set; }
    public string? ContractName { get; set; }

    public bool Deleted { get; private set; }
    public int TempId { get; private set; }
    public double? BuildTime { get; private set; }
    public double? PlantTime { get; private set; }
    public WorldObjectState State { get; private set; }
    public int Direction { get; private set; }
    public int X { get; private set; }
    public int Y { get; private set; }
    public int? Z { get; private set; }
    public int WorldFlatId { get; private set; }
    public BuildingClassType? TargetBuildingClass { get; private set; }
    public string? TargetBuildingName { get; private set; }
    public int? Stage { get; private set; }
    public int? FinishedBuilds { get; private set; }
    public int? Builds { get; private set; }
    public int? RequiredStages { get; private set; }
    public ConstructionState? CurrentState { get; private set; }
    public FranchiseLocation? FranchiseLocation { get; private set; }
    public string? ItemOwner { get; private set; }
    public int? Visits { get; private set; }
    public bool NeverOpened { get; private set; }
    public int? UpgradeActionCount { get; private set; }
    public int? UpgradeActionCount2 { get; private set; }
    public string? UpgradeItemName { get; private set; }
    public string? BoughtGateName { get; private set; }
    public int? BuiltFloorCount { get; private set; }
    public long? ActivationTime { get; private set; }
    public long? InactiveTime { get; private set; }
    public int StreakLength { get; private set; }
    public int EnergyModifier { get; private set; }
    public bool GivenFreeItem { get; private set; }
    public string? RemodelItemName { get; private set; }
    public int? RemodelBuilds { get; private set; }
    public string? ParentMacroObjectId { get; private set; }
    public bool IsMacroObjectCandidate { get; private set; }
    public bool IsMoveLocked { get; private set; }
    public string? CustomName { get; private set; }
    public DateTime? HarvestEndTime { get; private set; }
    public List<CrewMember> CrewMembers { get; private set; } = [];
    public List<WorldObjectMechanicCounter> MechanicCounters { get; private set; } = [];
    public List<WorldObjectStorageItem> StorageItems { get; private set; } = [];
    public List<WorldObjectSlot> Slots { get; private set; } = [];
    public List<WorldObjectWorker> Workers { get; private set; } = [];

    public bool HasMechanicCounter(string mechanicType)
    {
        return MechanicCounters.Any(x => x.MechanicType == mechanicType);
    }

    public void IncrementMechanicCounter(string mechanicType)
    {
        var counter = MechanicCounters.FirstOrDefault(x => x.MechanicType == mechanicType);

        if (counter is null)
        {
            counter = new WorldObjectMechanicCounter(mechanicType);
            MechanicCounters.Add(counter);
        }

        counter.Increment();
    }

    public int GetMechanicCounter(string mechanicType)
    {
        return MechanicCounters.FirstOrDefault(x => x.MechanicType == mechanicType)?.Count ?? 0;
    }

    public void SetMechanicCounter(string mechanicType, int count)
    {
        var counter = MechanicCounters.FirstOrDefault(x => x.MechanicType == mechanicType);

        if (counter is null)
        {
            counter = new WorldObjectMechanicCounter(mechanicType);
            MechanicCounters.Add(counter);
        }

        counter.Add(count - counter.Count);
    }

    public void Rename(string name)
    {
        CustomName = name;
    }

    // HarvestMechanic::isHarvestReady + updateHarvestData
    public void HarvestEndTimer(int duration, bool countUpgradeAction)
    {
        var now = ServerUtils.GetCurrentUtcDateTime();

        // the client sets its timer when the action is queued, the transaction reaches the server later
        if (HarvestEndTime > now.AddMinutes(1))
            throw new Exception($"Harvest timer of {ItemName} is not finished");

        if (duration > 0)
            HarvestEndTime = now.AddSeconds(duration);

        if (countUpgradeAction)
            UpgradeActionCount = (UpgradeActionCount ?? 0) + 1;
    }

    public void AttachToMacroObject(string macroObjectName)
    {
        ParentMacroObjectId = macroObjectName;
    }

    public void AttachToMacroObjectAsCandidate(string macroObjectName)
    {
        ParentMacroObjectId = macroObjectName;
        IsMacroObjectCandidate = true;
    }

    public void UnlockMovement()
    {
        if (!IsMoveLocked) return;

        IsMoveLocked = false;
    }

    public void DetachFromMacroObject()
    {
        ParentMacroObjectId = null;
        IsMacroObjectCandidate = false;
    }

    public int GetHarvestStateCoinMultiplier(GameItem item)
    {
        if (item.IsCustomerSupplyState())
        {
            return Math.Max(Visits ?? 0, 1);
        }

        if (HasHotelGuests() || ClassName is BuildingClassType.MonorailStation or BuildingClassType.GondolaStation)
        {
            return Math.Max(item.GetHotelCustomersReq(), 1);
        }

        if (item.IsThemeParkSupply())
        {
            return Math.Max(GetThemeParkCustomersReq(), 1);
        }

        if (IsBusStop())
        {
            return Math.Max(GetBusStopCustomersReq(), 1);
        }

        return 1;
    }

    public (int Width, int Height) GetSize(GameItem item)
    {
        var isRotated = Direction % 2 == 1;

        return ((isRotated ? item.SizeY : item.SizeX) ?? 0, (isRotated ? item.SizeX : item.SizeY) ?? 0);
    }

    public int GetBonusPopulation()
    {
        return MechanicCounters.FirstOrDefault(x => x.MechanicType == "population_value_increase")?.Count ?? 0;
    }

    public int GetBonusAppraisal()
    {
        return MechanicCounters.FirstOrDefault(x => x.MechanicType == "appraisal_value_increase")?.Count ?? 0;
    }

    public int AddBonusAppraisal(int amount, string appraisalId)
    {
        var appraisal = GameSettingsManager.Instance.GetItem(ItemName)?.GetAppraisal(appraisalId);

        if (appraisal is null) return 0;

        var maxIncrease = appraisal.EffectiveMax - appraisal.EffectiveMin;

        if (maxIncrease <= 0) return 0;

        var current = GetBonusAppraisal();
        var newValue = Math.Clamp(current + amount, 0, maxIncrease);

        if (newValue == current) return 0;

        var counter = MechanicCounters.FirstOrDefault(x => x.MechanicType == "appraisal_value_increase");

        if (counter is null)
        {
            counter = new WorldObjectMechanicCounter("appraisal_value_increase");
            MechanicCounters.Add(counter);
        }

        counter.Add(newValue - current);

        return newValue - current;
    }

    public List<(PopulationItem Population, int Yield)> GetPopulationYields()
    {
        var populations = GameSettingsManager.Instance.GetItem(ItemName)?.GetPopulations() ?? [];

        return populations
            .Select((x, index) => index == 0 ? AddFloorPopulations(x) : x)
            .Select((x, index) => (x, index == 0 ? x.Minimum + Math.Clamp(GetBonusPopulation(), 0, Math.Max(0, x.Maximum - x.Minimum)) : x.Minimum))
            .ToList();
    }

    private PopulationItem AddFloorPopulations(PopulationItem population)
    {
        if (ClassName != BuildingClassType.CustomResidence)
        {
            return population;
        }

        var floors = Slots
            .Select(x => GameSettingsManager.Instance.GetItem(x.ItemName)?.Population)
            .OfType<PopulationItem>()
            .ToList();

        return new PopulationItem
        {
            Id = population.Id,
            Min = population.Minimum + floors.Sum(x => x.Minimum),
            Max = population.Maximum + floors.Sum(x => x.Maximum),
            Cap = (population.Cap ?? 0) + floors.Sum(x => x.Cap ?? 0)
        };
    }

    public int AddBonusPopulation(int amount)
    {
        var itemPopulation = GameSettingsManager.Instance.GetItem(ItemName)?.Population;

        if (itemPopulation is null) return 0;

        var population = AddFloorPopulations(itemPopulation);

        var maxIncrease = population.Maximum - population.Minimum;

        if (maxIncrease <= 0) return 0;

        var current = GetBonusPopulation();
        var newValue = Math.Clamp(current + amount, 0, maxIncrease);

        if (newValue == current) return 0;

        var counter = MechanicCounters.FirstOrDefault(x => x.MechanicType == "population_value_increase");

        if (counter is null)
        {
            counter = new WorldObjectMechanicCounter("population_value_increase");
            MechanicCounters.Add(counter);
        }

        counter.Add(newValue - current);

        return newValue - current;
    }

    public void UpdateStreakData(int activeDuration, int inactiveDuration, int maxStreakLength, int[] negativeStreakRewards)
    {
        var now = ServerUtils.GetCurrentTimeSeconds();

        if (ActivationTime.HasValue)
        {
            if (now - ActivationTime.Value < activeDuration)
                return;

            InactiveTime = ActivationTime.Value + activeDuration;
            ActivationTime = null;
        }

        if (!InactiveTime.HasValue || inactiveDuration <= 0)
            return;
        
        var remaining = inactiveDuration - (now - InactiveTime.Value);

        while (remaining < 0)
        {
            ApplyNegativeStreak(maxStreakLength, negativeStreakRewards);
            remaining += inactiveDuration;
        }

        InactiveTime = now - (inactiveDuration - remaining);
    }

    private void ApplyNegativeStreak(int maxStreakLength, int[] negativeStreakRewards)
    {
        if (StreakLength > 0)
            StreakLength = 0;

        if (maxStreakLength <= 0 || StreakLength > -maxStreakLength)
            StreakLength--;

        if (negativeStreakRewards.Length == 0)
            return;

        var index = Math.Min(-StreakLength, negativeStreakRewards.Length) - 1;

        EnergyModifier = Math.Max(0, EnergyModifier - negativeStreakRewards[index]);
    }

    public void MarkFreeItemGiven()
    {
        GivenFreeItem = true;
    }

    public void AddToStorage(string itemName, int amount = 1)
    {
        var item = StorageItems.FirstOrDefault(x => x.Name == itemName);

        if (item is null)
            StorageItems.Add(new WorldObjectStorageItem(itemName, amount));
        else
            item.AddAmount(amount);
    }

    public void RemoveFromStorage(string itemName, int amount = 1)
    {
        var item = StorageItems.FirstOrDefault(x => x.Name == itemName);

        if (item is null || item.Amount < amount)
            throw new Exception($"Not enough {itemName} in storage of object {WorldFlatId}");

        item.RemoveAmount(amount);

        if (item.Amount <= 0)
            StorageItems.Remove(item);
    }

    public void FillSlot(int slotIndex, string itemName, int numSlots)
    {
        if (slotIndex < 0 || slotIndex >= numSlots)
            throw new Exception($"Invalid slot index {slotIndex} on object {WorldFlatId}");

        if (Slots.Any(x => x.SlotIndex == slotIndex))
            throw new Exception($"Slot {slotIndex} is already filled on object {WorldFlatId}");

        Slots.Add(new WorldObjectSlot(slotIndex, itemName));
    }

    public string EmptySlot(int slotIndex)
    {
        var slot = Slots.FirstOrDefault(x => x.SlotIndex == slotIndex);

        if (slot is null)
            throw new Exception($"Slot {slotIndex} is already empty on object {WorldFlatId}");

        Slots.Remove(slot);

        return slot.ItemName;
    }

    public int FillNextSlot(string itemName, int numSlots)
    {
        for (var i = 0; i < numSlots; i++)
        {
            if (Slots.Any(x => x.SlotIndex == i)) continue;

            Slots.Add(new WorldObjectSlot(i, itemName));

            return i;
        }

        throw new Exception($"No empty slot available on object {WorldFlatId}");
    }

    public GameItem GetLastFloorItem()
    {
        var floorName = Slots.MaxBy(x => x.SlotIndex)?.ItemName ?? throw new Exception($"No floor on object {WorldFlatId}");

        return GameSettingsManager.Instance.GetItem(floorName) ?? throw new Exception($"Can't find game item for {floorName}");
    }

    public string RollRandomZooAnimal()
    {
        var lootTable = GameSettingsManager.Instance.GetLootTable($"zoo_animals_{GetItemName()}")
            ?? throw new Exception($"No loot table defined for enclosure {GetItemName()}");

        var animalName = lootTable.RollItemName();

        AddToStorage(animalName);

        return animalName;
    }

    public void GrantInitialZooAnimal(int snuid)
    {
        var commons = GameSettingsManager.Instance.GetItemsByKeyword(GetItemName())
            .Where(x => x.HasKeyword("zoo_animal") && x.Rarity == "common")
            .ToList();

        if (commons.Count == 0) return;

        // client grants itself the animal locally without sending a transaction
        // (ZooEnclosure.addRandomAnimal): index = first 8 hex chars of MD5("{uid}::{itemName}") % count
        var hash = MD5.HashData(Encoding.UTF8.GetBytes($"{snuid}::{GetItemName()}"));
        var index = (int)(BinaryPrimitives.ReadUInt32BigEndian(hash) % (uint)commons.Count);

        AddToStorage(commons[index].Name);
    }

    public bool Supply(int maxStreakLength, int[] positiveStreakRewards, int maxEffect)
    {
        ActivationTime = ServerUtils.GetCurrentTimeSeconds();
        InactiveTime = null;

        if (StreakLength < 0)
            StreakLength = 0;

        if (maxStreakLength <= 0 || StreakLength < maxStreakLength)
            StreakLength++;

        if (positiveStreakRewards.Length == 0)
            return false;

        var index = Math.Min(StreakLength, positiveStreakRewards.Length) - 1;

        EnergyModifier += positiveStreakRewards[index];

        if (maxEffect > 0 && EnergyModifier > maxEffect)
        {
            EnergyModifier = maxEffect;
            return false;
        }

        return true;
    }

    public static WorldObject CreateFromWorldRect(WorldRectObject rectObj, BuildingClassType className, int tempId, int x, int y, int z, int worldFlatId)
    {
        var nowMs = (double)ServerUtils.GetCurrentTime();
        var nowSeconds = ServerUtils.GetCurrentTimeSeconds();

        var (state, plantTime) = className switch
        {
            BuildingClassType.Business => (WorldObjectState.Closed, nowMs),
            BuildingClassType.Factory => (WorldObjectState.Plowed, nowMs),
            BuildingClassType.Truck => (rectObj.State == "locked" ? WorldObjectState.Locked : WorldObjectState.Plowed, nowMs),
            _ when !className.IsHarvestableResource() => (WorldObjectState.Static, nowMs),
            _ when rectObj.ReadyIn is not null => (WorldObjectState.Planted, (nowSeconds - 2.75 * 60 + rectObj.ReadyIn.Value) * 1000),
            _ => (WorldObjectState.Grown, 0d)
        };

        return new WorldObject(rectObj.ItemName, className, rectObj.Contract, false, tempId, state, rectObj.Direction, nowSeconds, plantTime, x, y, z, worldFlatId);
    }

    private static WorldObjectState GetConstructedState(BuildingClassType className) => className switch
    {
        BuildingClassType.Business => WorldObjectState.Closed,
        BuildingClassType.Headquarter => WorldObjectState.Base,
        BuildingClassType.Plot or BuildingClassType.Factory or BuildingClassType.Ship or BuildingClassType.FerryShip
            or BuildingClassType.HarvestableShip or BuildingClassType.Airplane or BuildingClassType.Aircraftcarrier
            or BuildingClassType.Heliport or BuildingClassType.Amphitheater or BuildingClassType.LaunchPad
            or BuildingClassType.SantaSleigh => WorldObjectState.Plowed,
        BuildingClassType.Residence or BuildingClassType.Municipal or BuildingClassType.Landmark or BuildingClassType.Skyscraper
            or BuildingClassType.University or BuildingClassType.ZooEnclosure or BuildingClassType.Corporation
            or BuildingClassType.CustomResidence or BuildingClassType.XPromoBuilding => WorldObjectState.Planted,
        _ => WorldObjectState.Static
    };

    public void SetAsConstructionSite(string itemName, int maxStages)
    {
        State = WorldObjectState.Static;
        Stage = 0;
        FinishedBuilds = 0;
        Builds = 0;
        RequiredStages = maxStages;
        TargetBuildingName = ItemName;
        TargetBuildingClass = ClassName;
        CurrentState = GameSettingsManager.Instance.GetItem(ItemName)?.GetGates().Any(x => x.Name == "pre_build") == true
            ? ConstructionState.PreGate
            : ConstructionState.Idle;

        ItemName = itemName;
        ClassName = BuildingClassType.ConstructionSite;
    }

    public bool CompletePreGate()
    {
        if (CurrentState != ConstructionState.PreGate)
        {
            return false;
        }

        CurrentState = ConstructionState.Idle;
        return true;
    }

    public void AddConstructionStage()
    {
        Builds += 1;
        Stage += 1;
        FinishedBuilds = Builds;

        if (FinishedBuilds >= RequiredStages)
        {
            CurrentState = ConstructionState.AtGate;
        }
    }

    public bool IsConstructionComplete()
    {
        return FinishedBuilds is not null && RequiredStages is not null && FinishedBuilds >= RequiredStages;
    }

    public List<WorldObject> FinishConstruction()
    {
        if (TargetBuildingName is null || TargetBuildingClass is null)
            throw new Exception("Can't finish build");

        ItemName = TargetBuildingName;
        ClassName = TargetBuildingClass.Value;

        var initialState = GameSettingsManager.Instance.GetItem(ItemName)?.InitialState;
        State = initialState is null ? GetConstructedState(ClassName) : EnumExtensions.EnumExtensions.ParseFromDescription<WorldObjectState>(initialState);
        PlantTime = ServerUtils.GetCurrentTime();

        Stage = null;
        FinishedBuilds = null;
        Builds = null;
        TargetBuildingName = null;
        TargetBuildingClass = null;
        CurrentState = null;
        RequiredStages = null;

        var newObjects = new List<WorldObject>();

        // We need to construct the all bridge parts by ourselves
        if (ItemName == "bridge_standard")
        {
            var item = GameSettingsManager.Instance.GetItem(ItemName);

            if (item?.BridgeParts is null || item.BridgeCenterPart is null || item.BridgeRightPart is null) return [];

            foreach (var part in item.BridgeParts.Parts)
            {
                if (part.X is null || part.Y is null) continue;

                var partItemName = part.Type switch
                {
                    "center" => item.BridgeCenterPart,
                    "right" => item.BridgeRightPart,
                    _ => "bridge_left"
                };

                var newObject = new WorldObject(partItemName, BuildingClassType.BridgePart, null, false, 0, WorldObjectState.Open, 0, null, null, part.X.Value, part.Y.Value, 0, 1);

                newObject.State = WorldObjectState.Static;
                newObjects.Add(newObject);
            }
        }

        if (ClassName == BuildingClassType.Headquarter)
        {
            BuiltFloorCount = 1;
        }

        InitHarvestEndTime();

        return newObjects;
    }

    public void InitHarvestEndTime()
    {
        var gameItem = GameSettingsManager.Instance.GetItem(ItemName);
        var now = ServerUtils.GetCurrentUtcDateTime();

        HarvestEndTime = ClassName switch
        {
            BuildingClassType.Skyscraper => now.AddHours((gameItem?.GrowTime ?? 0) * 23),
            BuildingClassType.Corporation => now.AddSeconds(gameItem?.HarvestLoopConfig?.TimerDuration ?? 0),
            _ => HarvestEndTime
        };
    }

    // Client MapResource::getVisitReplayEquivalentActionString, no longer sent by the 2013 client
    public string GetVisitReplayAction()
    {
        return ClassName switch
        {
            BuildingClassType.ConstructionSite => "build",
            BuildingClassType.Wilderness => "clear",
            BuildingClassType.Plot or BuildingClassType.Factory or BuildingClassType.Ship => HasGrown() && !IsWithered() ? "harvest" : "",
            BuildingClassType.Residence or BuildingClassType.CustomResidence or BuildingClassType.Municipal or BuildingClassType.Landmark
                or BuildingClassType.Corporation or BuildingClassType.Skyscraper or BuildingClassType.University
                or BuildingClassType.XPromoBuilding or BuildingClassType.ZooEnclosure => "harvest",
            _ => ""
        };
    }

    public bool CanHarvest()
    {
        if (GetClassName().IsBusiness())
            return State == WorldObjectState.ClosedHarvestable;

        return HasGrown();
    }

    public bool HasGrown()
    {
        if (State == WorldObjectState.Grown) return true;
        if (State != WorldObjectState.Planted || PlantTime is null) return false;

        var currentTime = ServerUtils.GetCurrentTime();
        var timeElapsed = currentTime - PlantTime.Value;

        var item = GameSettingsManager.Instance.GetItem(GetItemName());
        var growTime = item?.GrowTime;

        if (growTime is null) return false;

        var settings = GameSettingsManager.Instance.GetSettings();
        var inGameDaySeconds = settings.InGameDaySeconds;
        var growMultiplier = settings.GrowMultiplier;
        var growTimeMs = growTime * (inGameDaySeconds * 1000.0) * growMultiplier;

        return timeElapsed >= growTimeMs;
    }

    public void SetReadyToHarvest()
    {
        State = WorldObjectState.Grown;
    }

    // Skyscraper/Corporation::makeReady only reset their harvestEndTS
    public void MakeInstantReady()
    {
        if (ClassName is BuildingClassType.Skyscraper or BuildingClassType.Corporation)
        {
            HarvestEndTime = ServerUtils.GetCurrentUtcDateTime();
        }
        else if (ClassName == BuildingClassType.Heliport)
        {
            Plow();
        }
        else
        {
            SetReadyToHarvest();
        }
    }

    public bool IsWithered()
    {
        if (State != WorldObjectState.Grown && State != WorldObjectState.Planted) return false;
        if (PlantTime is null) return false;

        var item = GameSettingsManager.Instance.GetItem(GetItemName());

        if (item is null || !item.AllowWither) return false;

        var growTime = item.GrowTime;

        if (growTime is null) return false;

        var settings = GameSettingsManager.Instance.GetSettings();
        var witherTimeMs = growTime.Value * (settings.InGameDaySeconds * 1000.0) * settings.WitherMultiplier;

        return ServerUtils.GetCurrentTime() - PlantTime.Value >= witherTimeMs;
    }

    public void Plow()
    {
        ContractName = null;
        PlantTime = null;
        State = WorldObjectState.Plowed;
        Workers.Clear();
        Travelers.Clear();
    }

    public (int CoinYield, int CashYield) Harvest(long? plantTime = null)
    {
        var coinYield = 0;
        var cashYield = 0;
        IsTaxiReady = false;

        if (ContractName is not null)
        {
            var gameItem = GameSettingsManager.Instance.GetItem(ContractName);

            if (gameItem is not null)
            {
                coinYield = gameItem.CoinYield ?? 0;
                cashYield = gameItem.CashYield ?? 0;
            }

            State = WorldObjectState.Plowed;
            UpgradeActionCount = (UpgradeActionCount ?? 0) + 1;
            ContractName = null;
            Workers.Clear();
        }
        else
        {
            var gameItem = GameSettingsManager.Instance.GetItem(ItemName);

            if (gameItem is not null)
            {
                coinYield = gameItem.CoinYield ?? 0;
                cashYield = gameItem.CashYield ?? 0;

                if (!ClassName.IsBusiness() && gameItem.Upgrade?.CanCountUpgradeActions() == true)
                    UpgradeActionCount = (UpgradeActionCount ?? 0) + 1;
            }
        }

        // This is harvesting Residence
        if (HasGrown())
        {
            State = WorldObjectState.Planted;
            PlantTime = plantTime ?? ServerUtils.GetCurrentTime();
        }
        
        var harvestedItem = GetGameItem();

        if (harvestedItem?.IsStorageSupply() == true || harvestedItem?.IsThemeParkSupply() == true)
        {
            CloseStorageSupply();
        }
        else if (ClassName.IsBusiness() || harvestedItem?.GetSupplyStateMechanicClass() is not null)
        {
            State = WorldObjectState.Closed;
            Visits = 0;
        }
        else if (IsBusStop())
        {
            Visits = 0;
        }

        return (coinYield, cashYield);
    }

    public (int CoinYield, int CashYield) HarvestFranchise(int playerLevel)
    {
        var coinYield = 0;
        var cashYield = 0;

        var gameItem = GameSettingsManager.Instance.GetItem(ItemName);

        if (gameItem is not null)
        {
            coinYield = gameItem.CoinYield ?? 0;
            cashYield = gameItem.CashYield ?? 0;
        }

        if (FranchiseLocation is not null)
        {
            FranchiseLocation.CommodityLeft = 0;
            FranchiseLocation.TimeLastCollected = ServerUtils.GetCurrentTimeSeconds();
            FranchiseLocation.MoneyCollected += coinYield;
            FranchiseLocation.CustomersServed++;
            FranchiseLocation.TryLevelUpStar();
        }

        CountBusinessUpgradeAction(gameItem, playerLevel);

        return (coinYield, cashYield);
    }

    public void HarvestGreenHouse()
    {
        ContractName = null;
        State = WorldObjectState.Plowed;
    }

    public void OpenBusiness(int playerLevel)
    {
        var gameItem = GetGameItem();

        if (!ClassName.IsBusiness() && gameItem?.GetSupplyStateMechanicClass() is null) throw new Exception("Can't open other than business building, class name is: " + ClassName + "");
        if (State == WorldObjectState.Open || State == WorldObjectState.ClosedHarvestable) throw new Exception($"Building {WorldFlatId} is already open (state {State}, visits {Visits})");

        Visits = 0;
        PlantTime = ServerUtils.GetCurrentTime();
        State = WorldObjectState.Open;
        NeverOpened = false;
        CountBusinessUpgradeAction(gameItem, playerLevel);

        if (FranchiseLocation is not null)
        {
            FranchiseLocation.TimeLastOperated = ServerUtils.GetCurrentTimeSeconds();
        }
    }

    public void CountBusinessUpgradeAction(GameItem? gameItem, int playerLevel)
    {
        if (!CanCountBusinessUpgradeActions(gameItem, playerLevel)) return;

        UpgradeActionCount = (UpgradeActionCount ?? 0) + 1;
    }

    private static bool CanCountBusinessUpgradeActions(GameItem? gameItem, int playerLevel)
    {
        return gameItem?.Upgrade?.CanCountUpgradeActions() == true && playerLevel >= GameSettingsManager.Instance.GetSettings().BusinessUpgradesRequiredLevel;
    }
    
    public void PrepareForStorage(int playerLevel)
    {
        // Factory::prepareForStoragePreDetach
        if (ClassName == BuildingClassType.Factory)
        {
            State = WorldObjectState.Plowed;
            ContractName = null;
            return;
        }

        // Business::prepareForStoragePreDetach
        if (ClassName == BuildingClassType.Business)
        {
            if ((State == WorldObjectState.Open && CanCountBusinessUpgradeActions(GameSettingsManager.Instance.GetItem(ItemName), playerLevel)) || State == WorldObjectState.ClosedHarvestable)
            {
                UpgradeActionCount = Math.Max((UpgradeActionCount ?? 0) - 1, 0);
            }

            State = WorldObjectState.Closed;
            Visits = 0;
            PlantTime = ServerUtils.GetCurrentTime();
        }
    }

    public bool IsFranchiseSupplied()
    {
        return FranchiseLocation is not null && FranchiseLocation.CommodityLeft > 0;
    }

    public void SetFranchiseLocation(FranchiseLocation franchiseLocation, string itemOwner)
    {
        FranchiseLocation = franchiseLocation;
        ItemOwner = itemOwner;
    }

    public bool UpdateVisits(int visits)
    {
        var gameItem = GetGameItem();
        var isStorageSupply = gameItem?.IsStorageSupply() == true;
        var isThemeParkSupply = gameItem?.IsThemeParkSupply() == true;

        if (!ClassName.IsBusiness() && !(gameItem?.IsCustomerSupplyState() ?? false) && !isStorageSupply && !isThemeParkSupply)
        {
            return false;
        }

        if (State != WorldObjectState.Open || ((isStorageSupply || isThemeParkSupply) && !IsStorageSupplied()))
        {
            return false;
        }

        if (gameItem is null)
            throw new Exception("Can't find game item for business building");

        var maxVisits = isStorageSupply ? GetSupplyCustomersReq()
            : isThemeParkSupply ? GetThemeParkCustomersReq()
            : gameItem.CommodityRequired;

        if (maxVisits is null)
            throw new Exception("Can't find max visits for business building");

        Visits = (Visits ?? 0) + visits;

        if (Visits >= maxVisits)
        {
            State = WorldObjectState.ClosedHarvestable;
        }

        return true;
    }

    public bool IsMechanicGateComplete(GameItem item, string data)
    {
        var gate = item.GetMechanicGate(data);

        return gate is null || GetMechanicCounter(data) >= gate.GetSingleKey().Amount;
    }

    public void UpgradeBuilding(GameItem item, string newItemName)
    {
        ItemName = newItemName;
        UpgradeItemName = null;
        UpgradeActionCount = 0;
        UpgradeActionCount2 = 0;
        BoughtBusinessCount = null;
        BoughtGateName = null;
        MechanicCounters.RemoveAll(x => x.MechanicType == "pre_upgrade");

        if (ClassName == BuildingClassType.Municipal && item.Behavior is "upgradable" or "ticket")
        {
            State = WorldObjectState.Grown;
        }

        if (ClassName == BuildingClassType.Business && !item.IsDummyObject)
        {
            State = WorldObjectState.ClosedHarvestable;

            var gameItem = GameSettingsManager.Instance.GetItem(ItemName);

            if (gameItem is null)
                throw new Exception("Can't find game item for business building");

            var maxVisits = gameItem.CommodityRequired;

            if (maxVisits is null)
                throw new Exception("Can't find max visits for business building");

            Visits = maxVisits;
        }
    }

    public void StartRemodel(string skinItemName)
    {
        RemodelItemName = skinItemName;
        RemodelBuilds = 0;
    }

    public bool IsRemodeling()
    {
        return RemodelItemName is not null;
    }

    public bool AddRemodelBuild()
    {
        if (RemodelItemName is null) throw new Exception("Building is not being remodeled");

        RemodelBuilds = (RemodelBuilds ?? 0) + 1;

        return RemodelBuilds >= GetRemodelRequiredBuilds();
    }

    public int GetRemodelRequiredBuilds()
    {
        if (RemodelItemName is null) throw new Exception("Building is not being remodeled");

        var gameItem = GameSettingsManager.Instance.GetItem(ItemName);
        var baseItem = gameItem?.GetFirstDeriveItem(gameItem);
        var definition = baseItem?.GetRemodelDefinitionByName(RemodelItemName);
        var gate = baseItem?.GetGates().FirstOrDefault(x => x.Name == definition?.GateName);
        var amount = gate?.Keys.FirstOrDefault(x => x?.Name == "builds")?.Amount;

        if (amount is null) throw new Exception($"Can't find remodel gate for {RemodelItemName}");

        return amount.Value;
    }

    public int FinishRemodel()
    {
        if (RemodelItemName is null) throw new Exception("Building is not being remodeled");

        var skinItem = GameSettingsManager.Instance.GetItem(RemodelItemName);

        ItemName = RemodelItemName;
        RemodelItemName = null;
        RemodelBuilds = null;

        return skinItem?.RemodelXp ?? 0;
    }

    public void ReplaceWith(string itemName, BuildingClassType className, int direction, int x, int y, int? z, WorldObjectState state)
    {
        ItemName = itemName;
        ClassName = className;
        X = x;
        Y = y;
        Z = z;
        Direction = direction;
        State = state;
    }

    public void UpdateTrackState(WorldObjectState state)
    {
        if (ClassName is not (BuildingClassType.MonorailTrack or BuildingClassType.GondolaTrack) || state < WorldObjectState.StraightNeSw)
        {
            throw new DomainException(GameErrorType.InvalidState, $"Can't set state {state} on {ItemName}");
        }

        State = state;
    }

    public void MoveTo(int x, int y, int z, int direction)
    {
        // TODO: Check if position is free
        X = x;
        Y = y;
        Z = z;
        Direction = direction;
    }

    public void StartContract(string contractName, WorldObjectState state, long? plantTime = null)
    {
        ContractName = contractName;
        PlantTime = plantTime ?? ServerUtils.GetCurrentTime();
        State = state;
        Workers.Clear();
        Travelers.Clear();

        // Why don't ships work like plots?
        // plowed means ready
        // planted, planted
        // grown, grown
        // but receive plowed in start contract transaction
        if (ClassName == BuildingClassType.HarvestableShip)
        {
            State = WorldObjectState.Planted;
        }
    }

    public void UpdateWorldFlatId(int id)
    {
        if (WorldFlatId != 1) throw new Exception($"Can't modify WorldFlatId {WorldFlatId} to {id}");

        WorldFlatId = id;
    }

    public WorldObject LoadObject(WorldObjectDto worldObjectDto)
    {
        Builds = worldObjectDto.Builds;
        BuildTime = worldObjectDto.BuildTime;
        ClassName = Enum.Parse<BuildingClassType>(worldObjectDto.ClassName);
        ContractName = worldObjectDto.ContractName;
        Deleted = worldObjectDto.Deleted;
        Direction = worldObjectDto.Direction;
        FinishedBuilds = worldObjectDto.FinishedBuilds;
        ItemName = worldObjectDto.ItemName;
        PlantTime = worldObjectDto.PlantTime;
        X = worldObjectDto.Position.X;
        Y = worldObjectDto.Position.Y;
        Z = worldObjectDto.Position.Z;
        Stage = worldObjectDto.Stage;
        State = EnumExtensions.EnumExtensions.ParseFromDescription<WorldObjectState>(worldObjectDto.State);
        TargetBuildingClass = worldObjectDto.TargetBuildingClass is null ? null : Enum.Parse<BuildingClassType>(worldObjectDto.TargetBuildingClass);
        TargetBuildingName = worldObjectDto.TargetBuildingName;
        TempId = -1;
        WorldFlatId = worldObjectDto.WorldFlatId;

        return this;
    }

    public void CleanTempId()
    {
        TempId = -1;
    }

    public void Close()
    {
        if (!ClassName.IsBusiness()) return;

        State = WorldObjectState.Closed;
    }

    public int GetSellPrice()
    {
        if (ClassName == BuildingClassType.ConstructionSite)
        {
            var targetItem = TargetBuildingName is null ? null : GameSettingsManager.Instance.GetItem(TargetBuildingName);

            if (targetItem is null) return 0;

            return targetItem.Goods > 0 ? targetItem.GetSellPrice() : targetItem.Cost ?? 0;
        }

        var gameItem = GameSettingsManager.Instance.GetItem(ItemName);

        if (gameItem is null) return 0;

        return ClassName switch
        {
            BuildingClassType.Headquarter or BuildingClassType.LotSite or BuildingClassType.TrainTracks or BuildingClassType.FerryShip => 0,
            BuildingClassType.Business when FranchiseLocation is not null => 0,
            BuildingClassType.Mall or BuildingClassType.Party or BuildingClassType.Subway or BuildingClassType.ThemePark when gameItem.IsSellSendsToInventory => 0,
            BuildingClassType.Garden => (int)((gameItem.Cost ?? 0) * GameSettingsManager.Instance.GetSettings().SellBackRatio),
            BuildingClassType.GreenHouse => 25000,
            _ => gameItem.GetSellPrice()
        };
    }

    public string GetItemName()
    {
        if (TargetBuildingName is not null)
            return TargetBuildingName;

        if (ContractName is not null)
            return ContractName;

        return ItemName;
    }

    public string GetBuildingItemName()
    {
        return TargetBuildingName ?? ItemName;
    }

    public BuildingClassType GetClassName()
    {
        var className = ClassName;

        if (ClassName == BuildingClassType.ConstructionSite)
        {
            if (TargetBuildingClass is null)
                throw new Exception("TargetBuildingClass can't be null with ConstructionSite");

            className = TargetBuildingClass.Value;
        }

        return className;
    }

    public void UpgradeHeadquarterFloor()
    {
        if (BuiltFloorCount is null) throw new Exception("Floor count can't be null for Headquarters");

        BuiltFloorCount++;
    }

    public void BoostPlot()
    {
        if (GetClassName() is not (BuildingClassType.Plot or BuildingClassType.Ship))
        {
            throw new Exception($"Can't water {ClassName}");
        }

        BoostGrowth();
    }

    // From HarvestableResource::visitBoost
    private void BoostGrowth()
    {
        var settings = GameSettingsManager.Instance.GetSettings();
        var growTimeMs = GetGrowTimeMs();
        var visitBoost = growTimeMs * settings.BoostGrowMultiplier;
        var instantLimit = settings.BoostGrowInstantHourLimit / 23.0 * settings.DailyCollectCycleTimeSeconds * 1000 * settings.GrowMultiplier;
        var growTimeLeft = growTimeMs - (ServerUtils.GetCurrentTime() - (PlantTime ?? throw new Exception($"Can't boost {ItemName} without plantTime")));

        if (growTimeLeft < visitBoost || growTimeMs <= instantLimit)
        {
            SetFullGrown();
        }
        else
        {
            PlantTime -= visitBoost;
        }
    }

    public void PlantMechanicContract(string contractName)
    {
        if (State != WorldObjectState.Plowed) throw new Exception($"Can't plant {contractName} on {ItemName} in state {State}");

        StartContract(contractName, WorldObjectState.Planted);
    }

    public void BoostMechanicContract()
    {
        if (State != WorldObjectState.Planted)
        {
            throw new Exception($"No contract to boost on {ItemName}");
        }

        BoostGrowth();
    }

    public void UnwitherMechanicContract()
    {
        if (!IsWithered())
        {
            throw new Exception($"No withered contract on {ItemName}");
        }

        SetFullGrown();
    }

    public int GetMechanicContractInstaReadyCost(double costMultiplier)
    {
        if (State != WorldObjectState.Planted || PlantTime is null) throw new Exception($"No contract to make ready on {ItemName}");

        return (int)Math.Round(Math.Max(GetHoursUntilReady() * costMultiplier, 1), MidpointRounding.AwayFromZero);
    }

    // From HarvestableResource::setFullGrown
    public void SetFullGrown()
    {
        PlantTime = ServerUtils.GetCurrentTime() - GetGrowTimeMs();
        State = WorldObjectState.Grown;
    }

    private double GetGrowTimeMs()
    {
        var growTime = GameSettingsManager.Instance.GetItem(GetItemName())?.GrowTime ?? throw new Exception($"Can't find growTime for {GetItemName()}");
        var settings = GameSettingsManager.Instance.GetSettings();

        return growTime * settings.InGameDaySeconds * 1000.0 * settings.GrowMultiplier;
    }

    public void SetDirection(int direction)
    {
        Direction = direction;
    }

    public WorldObject Clone(int tempId, int x, int y, int z, int id)
    {
        var state = GetConstructedState(ClassName) == WorldObjectState.Planted ? WorldObjectState.Planted : State;

        var plantTime = ClassName == BuildingClassType.Plot ? PlantTime : ServerUtils.GetCurrentTime();

        return new WorldObject(ItemName, ClassName, ContractName, Deleted, tempId, state, Direction, ServerUtils.GetCurrentTime(), plantTime, x, y, z, id);
    }

    private double GetHoursUntilReady()
    {
        var settings = GameSettingsManager.Instance.GetSettings();
        var growTime = GameSettingsManager.Instance.GetItem(GetItemName())?.GrowTime ?? 0;
        var growTimeMs = growTime * 1000.0 * settings.InGameDaySeconds * settings.GrowMultiplier;
        var timeLeftMs = growTimeMs - (ServerUtils.GetCurrentTime() - PlantTime!.Value);

        return Math.Max((long)(timeLeftMs / 1000), 0) / 3600.0;
    }

    private double PlotCostToMakeReady()
    {
        if (State != WorldObjectState.Planted || PlantTime is null) return 0;

        var settings = GameSettingsManager.Instance.GetSettings();

        return settings.InstantReadyCropCostConstant3 * Math.Pow(GetHoursUntilReady(), 0.4);
    }

    private double ResidenceCostToMakeReady()
    {
        if (State != WorldObjectState.Planted || PlantTime is null) return 0;

        var settings = GameSettingsManager.Instance.GetSettings();

        return settings.InstantReadyResidenceCostConstant5 * Math.Pow(GetHoursUntilReady(), 0.25);
    }

    // Corporation::getUnroundedCashCostToMakeReady
    private double CorporationCostToMakeReady()
    {
        var hoursLeft = (HarvestEndTime - ServerUtils.GetCurrentUtcDateTime())?.TotalHours ?? 0;
        if (hoursLeft <= 0) return 0;

        var settings = GameSettingsManager.Instance.GetSettings();

        return settings.InstantReadyResidenceCostConstant5 * Math.Pow(hoursLeft, 0.25);
    }

    public double GetUnroundedCostToMakeReady(double airplaneGrowTimeDiscount = 0)
    {
        return ClassName switch
        {
            BuildingClassType.Plot => PlotCostToMakeReady(),
            BuildingClassType.Ship => ShipCostToMakeReady(),
            BuildingClassType.HarvestableShip => ShipCostToMakeReady(),
            BuildingClassType.Residence or BuildingClassType.Skyscraper or BuildingClassType.CustomResidence => ResidenceCostToMakeReady(),
            BuildingClassType.Corporation => CorporationCostToMakeReady(),
            BuildingClassType.Airplane => AirplaneCostToMakeReady(airplaneGrowTimeDiscount),
            BuildingClassType.LaunchPad => 3,
            BuildingClassType.SantaSleigh => GameSettingsManager.Instance.GetItem(ItemName)?.InstantReadyCost ?? 0,
            BuildingClassType.Heliport => HeliportCostToMakeReady(),
            _ => throw new NotImplementedException()
        };
    }

    public int GetCostToMakeReady(double airplaneGrowTimeDiscount = 0)
    {
        return (int)Math.Max(Math.Ceiling(GetUnroundedCostToMakeReady(airplaneGrowTimeDiscount)), 1);
    }

    public WorldObject GetGreenHousePlot()
    {
        return new WorldObject("plot_crop", BuildingClassType.Plot, ContractName, Deleted, TempId, State, Direction, BuildTime, PlantTime, X, Y, Z ?? 0, 0);
    }

    public void AddCrewMember(Player? crew)
    {
        CrewMembers.Add(new CrewMember(crew));
    }

    public int GetFreeCrewSlots(string? gateName)
    {
        var gates = GameSettingsManager.Instance.GetItem(GetItemName())?.GetGates() ?? [];
        var gate = string.IsNullOrEmpty(gateName) ? gates.FirstOrDefault() : gates.FirstOrDefault(x => x.Name == gateName);
        var requiredCrew = gate?.Keys.FirstOrDefault(x => x?.Name == "required_crew")?.Amount ?? 0;

        return Math.Max(0, requiredCrew - CrewMembers.Count);
    }

    public bool IsCrewGateComplete(string gateName, int crewBonus)
    {
        var gates = GameSettingsManager.Instance.GetItem(GetItemName())?.GetGates() ?? [];

        return gates.Any(x => x.Name == gateName && x.Type == "crew") && GetFreeCrewSlots(gateName) <= crewBonus;
    }

    public int GetMaxWorkers()
    {
        if (ContractName is null) return 0;

        return GameSettingsManager.Instance.GetItem(ContractName)?.GetMaxWorkers() ?? 0;
    }

    public int GetRemainingWorkerSpots()
    {
        return Math.Max(GetMaxWorkers() - Workers.Count, 0);
    }

    public int CountPurchasedWorkers()
    {
        return Workers.Count(x => x.IsPurchased());
    }

    public void AddPurchasedWorker()
    {
        if (GetRemainingWorkerSpots() <= 0)
            throw new Exception($"No worker spot left on object {WorldFlatId}");

        Workers.Add(new WorldObjectWorker(-(CountPurchasedWorkers() + 1)));
    }

    public void SetUpgradeItemName(string upgradeItemName)
    {
        UpgradeItemName = upgradeItemName;
    }

    public void SetGateBought(string gateName)
    {
        BoughtGateName = gateName;
    }

    public void CountUpgradeAction()
    {
        UpgradeActionCount = (UpgradeActionCount ?? 0) + 1;
    }

    public void SetUpgradeAction(int amount)
    {
        UpgradeActionCount = amount;
    }

    // TrainManager::performSchedulePurchase
    //platform 1 = sell trains in upgradeActionCount2, platform 2 = tourist trains
    public void CountTrainUpgradeAction(GameItem schedule, TrainOperationType operation)
    {
        bool? countSecondAction = ItemName switch
        {
            "train_platform" => schedule.Goods > 0,
            "train_platform_2" => operation == TrainOperationType.Sell && !string.IsNullOrEmpty(schedule.TrainTourist?.Table),
            _ => null
        };

        if (countSecondAction is null) return;

        if (countSecondAction.Value)
            UpgradeActionCount2 = (UpgradeActionCount2 ?? 0) + 1;
        else
            UpgradeActionCount = (UpgradeActionCount ?? 0) + 1;
    }

    public int GetStatusGateKeyValue(string key)
    {
        return key switch
        {
            "upgradeActionCount" or "harvestCounter" => UpgradeActionCount ?? 0,
            "upgradeActionCount2" => UpgradeActionCount2 ?? 0,
            _ => throw new Exception($"Status gate key {key} is not supported")
        };
    }

    public void CompleteStatusGateKey(string key, int amount)
    {
        if (GetStatusGateKeyValue(key) >= amount) return;

        if (key == "upgradeActionCount2")
        {
            UpgradeActionCount2 = amount;
        }
        else
        {
            SetUpgradeAction(amount);
        }
    }
}