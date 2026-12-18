using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ProjectMage.character.buffs;
using ProjectMage.hit;

namespace SaS2Resalter;

/// <summary>Armor defense divisor and status effect ratios. They apply to players and monsters.</summary>
[HarmonyPatch]
public static class GlobalRulesPatch
{
    private static float ArmorDivisor() => RuleStore.Globals?.ArmorDivisor ?? GlobalRules.VanillaArmorDivisor;

    [HarmonyPatch(typeof(HitManager), nameof(HitManager.GetAdjustedDamage))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Armor(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        return ILPatch.Constant(code, GlobalRules.VanillaArmorDivisor, 1,
            AccessTools.Method(typeof(GlobalRulesPatch), nameof(ArmorDivisor)), original);
    }

    [HarmonyPatch(typeof(CharBuff), nameof(CharBuff.SetBuff))]
    [HarmonyPrefix]
    // ReSharper disable once InconsistentNaming
    private static void SetBuffPrefix(CharBuff __instance, ref float power, ref float duration, ref float addBuild)
    {
        var status = RuleStore.Globals?.For(__instance.ID);
        if (status == null) return;
        power *= status.Damage;
        duration *= status.Duration;
        addBuild *= status.Buildup;
    }

    [HarmonyPatch(typeof(CharBuff), "GetBuildThresh")]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void ThresholdPostfix(CharBuff __instance, ref float __result)
    {
        var status = RuleStore.Globals?.For(__instance.ID);
        if (status != null) __result *= status.Threshold;
    }
}
