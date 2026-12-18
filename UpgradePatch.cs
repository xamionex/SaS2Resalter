using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using LootHero.loot;
using ProjectMage.player;
using ProjectMage.player.menu.levels;

namespace SaS2Resalter;

/// <summary>
/// Upgrade materials per item and level. GetMatCount only receives the level, so its callers are
/// rewritten to remember which PlayerItem.upgrade they read last.
/// </summary>
[HarmonyPatch]
public static class UpgradePatch
{
    private static PlayerItem _item;
    private static readonly HashSet<string> Patched = new();
    private static int _targets = int.MaxValue;
    private static readonly HashSet<string> Unknown = new();

    [HarmonyPatch(typeof(LevelEnhance), nameof(LevelEnhance.GetLootStr))]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void GetLootStrPostfix(LootDef lDef, int upgrade, ref string __result)
    {
        var material = RuleStore.Upgrades?.Material(lDef?.name ?? "", upgrade);
        if (material == null) return;
        if (LootCatalog.GetLootIdxOrNegative(material) < 0)
        {
            if (Unknown.Add(material)) RuleStore.Log?.Invoke("[Rules] Unknown upgrade material: " + material);
            return;
        }
        __result = material;
    }

    private static void Track(PlayerItem item) => _item = item;

    private static int MatCount(int level)
    {
        var item = _item;
        _item = null;
        var vanilla = LevelEnhance.GetMatCount(level);
        var rules = RuleStore.Upgrades;
        // All callers must agree, otherwise the check and the material removal could differ.
        if (rules == null || item == null || Patched.Count < _targets) return vanilla;
        if (item.lootIdx < 0 || item.lootIdx >= LootCatalog.lootDef.Count) return vanilla;
        var count = rules.Count(LootCatalog.lootDef[item.lootIdx].name, level);
        return count > 0 ? count : vanilla;
    }

    [HarmonyPatch]
    public static class CallerPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var methods = new[]
            {
                "ProjectMage.player.menu.levels.LevelEnhance:UpdateKeys",
                "ProjectMage.player.menu.levels.LevelEnhance:UpdateSelected",
                "ProjectMage.player.menu.levels.LevelEnhanceConfirm:SetItems",
                "Menumancer.UIFormat.UIDefs.UIDefCraftingBar:Draw"
            };
            var found = methods.Select(name => (MethodBase)AccessTools.Method(name)).Where(m => m != null).ToList();
            _targets = methods.Length;
            return found;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var source = instructions.ToList();
            var upgrade = AccessTools.Field(typeof(PlayerItem), "upgrade");
            var getCount = AccessTools.Method(typeof(LevelEnhance), nameof(LevelEnhance.GetMatCount));
            var name = original.DeclaringType?.Name + "." + original.Name;
            if (!source.Any(i => i.Calls(getCount)) || !source.Any(i => i.LoadsField(upgrade)))
            {
                RuleStore.Log?.Invoke("[Rules] Upgrade count pattern not found in " + name + ", keeping vanilla counts.");
                return source;
            }

            var result = new List<CodeInstruction>();
            foreach (var instruction in source)
            {
                if (instruction.LoadsField(upgrade))
                {
                    var dup = new CodeInstruction(OpCodes.Dup);
                    dup.labels.AddRange(instruction.labels);
                    dup.blocks.AddRange(instruction.blocks);
                    instruction.labels.Clear();
                    instruction.blocks.Clear();
                    result.Add(dup);
                    result.Add(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(UpgradePatch), nameof(Track))));
                }
                else if (instruction.Calls(getCount))
                {
                    instruction.operand = AccessTools.Method(typeof(UpgradePatch), nameof(MatCount));
                }
                result.Add(instruction);
            }
            Patched.Add(name);
            return result;
        }
    }
}
