using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.QuestSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.EnumExtensions;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void InitializeQuestStartValues()
    {
        foreach (var quest in Quests.Where(x => x.QuestType == QuestType.Active))
        {
            InitializeQuestStartValues(quest);
        }
    }

    public void InitializeQuestStartValues(Quest quest)
    {
        var tasks = QuestSettingsManager.Instance.GetItem(quest.Name)?.Tasks.Tasks ?? [];

        for (var index = 0; index < tasks.Count; index++)
        {
            var startKeys = GetQuestStartKey(tasks[index].Action);
            var currentValue = GetQuestCurrentValue(tasks[index]);

            if (startKeys is null || currentValue is null)
            {
                continue;
            }

            if (quest.GetExtraData(startKeys.Value.Key, startKeys.Value.SubKey) is not null)
            {
                continue;
            }

            quest.RemoveExtraData(startKeys.Value.Key);
            quest.SetExtraData(startKeys.Value.Key, startKeys.Value.SubKey, currentValue.Value - quest.Progress[index]);
        }
    }

    public (string Key, string SubKey)? GetQuestStartKey(string action)
    {
        return action switch
        {
            "incrementalPopulationCount" => ("incrementalPopulation", LastPlayedWorldType.ToDescriptionString()),
            "incrementalExpansionCount" => ("incrementalExpansion", ""),
            "gainLevels" => ("oldLevel", ""),
            "countLights" => ("oldLightCount", ""),
            _ => null
        };
    }

    private int? GetQuestCurrentValue(QuestTask task)
    {
        return task.Action switch
        {
            "incrementalPopulationCount" when task.PopulationId is not null => GetWorldByType(LastPlayedWorldType)?.GetCurrentPopulation(task.PopulationId),
            "incrementalPopulationCount" => GetWorldByType(LastPlayedWorldType)?.GetCurrentPopulation(),
            "incrementalExpansionCount" => ExpansionsPurchased,
            "gainLevels" => Level,
            "countLights" => CityLightCount,
            _ => null
        };
    }

    public void UpdateNeighborVisit(int neighborSnuid)
    {
        var now = ServerUtils.GetCurrentTimeSeconds();
        var neighborId = neighborSnuid.ToString();

        foreach (var quest in Quests.Where(x => x.QuestType == QuestType.Active))
        {
            var tasks = QuestSettingsManager.Instance.GetItem(quest.Name)?.Tasks.Tasks ?? [];

            for (var index = 0; index < tasks.Count; index++)
            {
                var task = tasks[index];

                if (task.Action != "uniqueNeighborVisit" || quest.Progress[index] + quest.Purchased[index] >= int.Parse(task.Total))
                {
                    continue;
                }

                if (quest.GetExtraData("neighborsVisited", neighborId) is { } lastVisit && now - lastVisit < int.Parse(task.Type ?? "0"))
                {
                    continue;
                }

                quest.SetExtraData("neighborsVisited", neighborId, now);
                quest.Progress[index] += 1;
            }
        }
    }

    public void UpdateNewNeighborQuests()
    {
        var neighborIds = Friends
            .Where(x => x.Status == FriendshipStatus.Accepted && !x.GetFriend().IsSamantha())
            .Select(x => x.GetFriend().Snuid.ToString())
            .ToList();

        foreach (var quest in Quests.Where(x => x.QuestType == QuestType.Active))
        {
            var tasks = QuestSettingsManager.Instance.GetItem(quest.Name)?.Tasks.Tasks ?? [];

            for (var index = 0; index < tasks.Count; index++)
            {
                var task = tasks[index];
                var total = int.Parse(task.Total);

                if (task.Action != "countNewNeighbors" || quest.Progress[index] + quest.Purchased[index] >= total)
                {
                    continue;
                }

                if (quest.GetExtraData("neighbors") is null)
                {
                    quest.SetExtraData("neighbors", "", neighborIds.Count);
                    
                    neighborIds.ForEach(id => quest.SetExtraData("neighbors", id, 0));
                }

                var startNeighborIds = quest.GetExtraDataSubKeys("neighbors");
                var required = Math.Min(Math.Max(task.Max - startNeighborIds.Count, 0), total);

                quest.Progress[index] = Math.Min(total - required + neighborIds.Except(startNeighborIds).Count(), total);
            }
        }
    }
}