using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Common.Settings;
using System.Text.Json.Serialization;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public class Quest
{
    public Quest(string name, int[] progress, int[] purchased, QuestType questType)
    {
        Name = name;
        Progress = progress;
        Purchased = purchased;
        QuestType = questType;
        CreatedAt = ServerUtils.GetCurrentDateTime();
        Order = 999;
    }

    public Quest()
    {
    }

    public int Id { get; private set; }

    public string Name { get; set; } = string.Empty;

    public int[] Progress { get; set; } = [];

    public int[] Purchased { get; set; } = [];

    public QuestType QuestType { get; set; }

    public int Order { get; private set; }

    public QuestLocation Location { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public List<QuestExtraData> ExtraData { get; private set; } = [];

    public static Quest Create(Player player, string name, int length, QuestType questType)
    {
        var quest = new Quest(name, new int[length], new int[length], questType);
        player.InitializeQuestStartValues(quest);

        return quest;
    }

    public long? GetExtraData(string key, string subKey = "")
    {
        return ExtraData.FirstOrDefault(x => x.Key == key && x.SubKey == subKey)?.Value;
    }

    public List<string> GetExtraDataSubKeys(string key)
    {
        return ExtraData.Where(x => x.Key == key && x.SubKey != "").Select(x => x.SubKey).ToList();
    }

    public void SetExtraData(string key, string subKey, long value)
    {
        var data = ExtraData.FirstOrDefault(x => x.Key == key && x.SubKey == subKey);

        if (data is null)
        {
            ExtraData.Add(new QuestExtraData(key, subKey, value));
            return;
        }

        data.SetValue(value);
    }

    public void RemoveExtraData(string key)
    {
        ExtraData.RemoveAll(x => x.Key == key);
    }

    public bool IsCompleted()
    {
        var questItem = QuestSettingsManager.Instance.GetItem(Name);

        if (questItem is null) return false;

        var completed = true;

        for (var i = 0; i < Progress.Length; i++)
        {
            if ((Progress[i] + Purchased[i]) < int.Parse(questItem.Tasks.Tasks[i].Total))
            {
                completed = false;
                break;
            }
        }

        return completed;
    }

    public void ClaimRewards(Player player)
    {
        var questItem = QuestSettingsManager.Instance.GetItem(Name);

        if (questItem?.ResourceModifiers?.Rewards is null) return;

        foreach (var reward in questItem.ResourceModifiers.Rewards)
        {
            if (reward.Gold is not null)
                player.AddCoins(int.Parse(reward.Gold));

            if (reward.Coins is not null)
            {
                player.AddCoins(int.Parse(reward.Coins));
            }

            if (reward.PremiumGoods is not null)
            {
                player.AddPremiumGoods(int.Parse(reward.PremiumGoods));
            }

            if (reward.Xp is not null)
                player.AddXp(int.Parse(reward.Xp));

            if (reward.Goods is not null)
                player.AddGoods(int.Parse(reward.Goods));

            if (reward.Item is not null)
                player.AddGift(reward.Item, reward.ItemCount);

            if (reward.ItemUnlock is not null)
                player.SetSeenFlag(reward.ItemUnlock);

            if (reward.Energy is not null)
                player.AddEnergy(int.Parse(reward.Energy));

            if (reward.Gas is not null)
            {
                player.AddGas(int.Parse(reward.Gas));
            }

            if (reward.GrantHeadquarters)
                player.GrantCitySamHeadquarters();

            if (reward.Coupon is not null)
                player.GiveCoupon(reward.Coupon);
        }
    }

    public List<Quest> StartSequels(Player player)
    {
        var sequels = new List<Quest>();
        var sequelNames = (QuestSettingsManager.Instance.GetItem(Name)?.Sequels?.Sequels ?? [])
            .Select(x => x.Name)
            .Concat(QuestSettingsManager.Instance.GetAllQuests().Where(x => x.SpawnsFrom == Name).Select(x => x.Name))
            .Distinct();

        foreach (var sequelName in sequelNames)
        {
            var sequelItem = QuestSettingsManager.Instance.GetItem(sequelName);

            if (sequelItem is null || player.Quests.Any(x => x.Name == sequelName)) continue;

            // TODO: Add support for pending tasks
            var newQuest = Create(player, sequelItem.Name, sequelItem.Tasks.Tasks.Count, QuestType.Active);

            sequels.Add(newQuest);
        }

        return sequels;
    }

    public void PurchaseProgression(int index)
    {
        var questItem = QuestSettingsManager.Instance.GetItem(Name);

        if (questItem is null) return;

        // TODO: Check if it's ok
        var requiredAmount = int.Parse(questItem.Tasks.Tasks[index].Total);

        Purchased[index] = requiredAmount;
    }

    public void SetQuestType(QuestType questType)
    {
        QuestType = questType;
    }

    public void SetOrder(int order, QuestLocation location)
    {
        Order = order;
        Location = location;
    }
}