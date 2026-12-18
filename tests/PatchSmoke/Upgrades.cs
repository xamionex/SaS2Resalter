using System.Collections.Generic;
using HarmonyLib;
using LootHero.loot;
using ProjectMage.player;
using ProjectMage.player.menu.levels;
using SaS2Resalter;

internal static partial class Program
{
    private static void UpgradeCases(Harmony harmony)
    {
        var sword = Blank<LootDef>();
        sword.name = "test_sword";
        sword.type = 1;
        sword.flags = new List<int>();
        var ore = Blank<LootDef>();
        ore.name = "test_ore";
        LootCatalog.lootDef = new List<LootDef> { sword, ore };
        var vanilla = LevelEnhance.GetLootStr(sword, 0);

        Patch(harmony, typeof(UpgradePatch));
        Patch(harmony, typeof(UpgradePatch.CallerPatch));
        var item = Blank<PlayerItem>();
        item.lootIdx = 0;
        int Count()
        {
            AccessTools.Method(typeof(UpgradePatch), "Track").Invoke(null, new object[] { item });
            return (int)AccessTools.Method(typeof(UpgradePatch), "MatCount").Invoke(null, new object[] { 0 });
        }

        Write("rules/lootupgrades.json", "{\"groups\":{\"g\":{\"materials\":[{\"name\":\"test_ore\",\"req_count\":7}],\"items\":[\"test_sword\"]}}}");
        Check(LootCatalog.GetLootIdxOrNegative("test_ore") >= 0, "test material resolves");
        Check(LevelEnhance.GetLootStr(sword, 0) == "test_ore", "custom upgrade material");
        Check(Count() == 7, "custom material count (all four callers patched)");
        Delete("rules/lootupgrades.json");
        Check(LevelEnhance.GetLootStr(sword, 0) == vanilla && Count() == 1, "vanilla material and count restored");
    }
}
