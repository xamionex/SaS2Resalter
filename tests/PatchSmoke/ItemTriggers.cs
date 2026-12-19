using HarmonyLib;
using LootHero.loot;
using ProjectMage.character;
using ProjectMage.player;
using SaS2Resalter;

internal static partial class Program
{
    private static void ItemTriggerCases(Harmony harmony)
    {
        Patch(harmony, typeof(ItemTriggerPatch));
        var catalog = LootCatalog.lootDef;
        var players = PlayerMgr.player;
        var helm = Blank<LootDef>();
        helm.name = "helm";
        helm.flags = new System.Collections.Generic.List<int>();
        LootCatalog.lootDef = new System.Collections.Generic.List<LootDef> { helm };

        var player = Blank<Player>();
        player.isLocal = true;
        player.charIdx = -1;
        var stats = Blank<PlayerStats>();
        stats.stat = new int[9];
        player.stats = stats;
        var equipment = Blank<PlayerEquipment>();
        AccessTools.Field(typeof(PlayerEquipment), "p").SetValue(equipment, player);
        player.equipment = equipment;
        var item = Blank<PlayerItem>();
        item.lootIdx = 0;
        equipment.invItem = new System.Collections.Generic.List<PlayerItem> { item };
        equipment.equippedItem = new int[31];
        for (var i = 0; i < 31; i++) equipment.equippedItem[i] = i == 0 ? 0 : -1;
        PlayerMgr.player = new[] { player };

        var killer = Blank<Character>();
        killer.playerIdx = 0;
        killer.hp = 10f;
        var monster = Blank<Character>();
        monster.playerIdx = -1;
        monster.iteration = 1;

        void Kill() => Call(null, typeof(ItemTriggerPatch), "Killed", monster, killer);

        Write("item_ext.json",
            "{\"schema_version\":1,\"items\":{\"helm\":{\"affixes\":[{\"eid\":\"ADD_SALT_KILL\",\"value\":\"5\"},{\"eid\":\"ADD_GOLD_KILL\",\"value\":\"3\"}]}}}");
        Kill();
        Kill();
        Check(stats.xp == 5 && stats.silver == 3, "a death is rewarded once " + stats.xp + " " + stats.silver);
        monster.iteration = 2;
        Kill();
        Check(stats.xp == 10, "the next spawn is rewarded again " + stats.xp);
        player.isLocal = false;
        monster.iteration = 3;
        Kill();
        Check(stats.xp == 10, "another machine's player is left alone");
        Delete("item_ext.json");
        PlayerMgr.player = players;
        LootCatalog.lootDef = catalog;
    }
}
