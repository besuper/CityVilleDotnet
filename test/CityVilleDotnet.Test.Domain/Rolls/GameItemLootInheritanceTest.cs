using AwesomeAssertions;
using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Test.Domain.Rolls;

// test_loot_skyscraper_1: tables default + upgradeLoot, keywords test_loot_kw_a + test_loot_kw_b
[Collection("Domain")]
public class GameItemLootInheritanceTest
{
    [Fact]
    public void GameItem_Inheritance_OwnTable_ReplacesOnlyFirstParentTable()
    {
        var item = GameSettingsManager.Instance.GetItem("test_loot_skyscraper_3")!;

        item.RandomModifiersList.Select(x => x.Name).Should().Equal("upgradeLoot", "default");
        item.RandomModifiersList[1].Modifiers!.Single().TableName.Should().Be("test_loot_coin_20");
    }

    [Fact]
    public void GameItem_Inheritance_OwnKeyword_ReplacesOnlyFirstParentKeyword()
    {
        var item = GameSettingsManager.Instance.GetItem("test_loot_skyscraper_3")!;

        item.Keywords.Should().Equal("test_loot_kw_b", "test_loot_kw_c");
    }

    [Fact]
    public void GameItem_Inheritance_NothingOwn_InheritsEverything()
    {
        var item = GameSettingsManager.Instance.GetItem("test_loot_skyscraper_2")!;

        item.RandomModifiersList.Select(x => x.Name).Should().Equal("default", "upgradeLoot");
        item.Keywords.Should().Equal("test_loot_kw_a", "test_loot_kw_b");
    }

    [Fact]
    public void GameItem_Inheritance_DoNotInherit_KeepsOnlyOwnElements()
    {
        var item = GameSettingsManager.Instance.GetItem("test_loot_skyscraper_4")!;

        item.RandomModifiersList.Select(x => x.Name).Should().Equal("default");
        item.Keywords.Should().Equal("test_loot_kw_d");
    }
}
