using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ProjectMage.character;

namespace SaS2Resalter;

/// <summary>
/// Stamina regen, run speed, parry window and fall damage. The game shares this code with
/// monsters, so only player characters read the character sheet.
/// </summary>
[HarmonyPatch]
public static class PlayerMovementPatch
{
    private static float Player(Character c, string key, float vanilla)
    {
        return c != null && c.playerIdx > -1 ? RuleStore.SheetValue(key, vanilla) : vanilla;
    }

    private static float Regen(Character c) => Player(c, "stamina.Regen", 35f);
    private static float FallThreshold(Character c) => Player(c, "fallDamage.fall_Threshold", 800f);
    private static float FallDivisor(Character c) => Player(c, "fallDamage.fall_Divisor", 3000f);
    private static float RunSpeed(float speed, Character c) => Player(c, "mobility.RunSpeed_BaseSpeed", speed);

    private static MethodInfo Getter(string name) => AccessTools.Method(typeof(PlayerMovementPatch), name);

    private static CodeInstruction[] LoadField(MethodBase original, string field)
    {
        return new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(original.DeclaringType, field))
        };
    }

    [HarmonyPatch(typeof(CharUpdate), "UpdateStaminaAndPoise")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> StaminaRegen(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        return ILPatch.Constant(code, 35f, 1, Getter(nameof(Regen)), original,
            () => LoadField(original, "character"));
    }

    [HarmonyPatch(typeof(CharMovement), "Land")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Land(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        var result = ILPatch.Constant(code, 800f, 3, Getter(nameof(FallThreshold)), original,
            () => LoadField(original, "c"));
        return ILPatch.Constant(result, 3000f, 1, Getter(nameof(FallDivisor)), original,
            () => LoadField(original, "c"));
    }

    [HarmonyPatch(typeof(CharUpdate), "SetParry")]
    [HarmonyPostfix]
    // ReSharper disable once InconsistentNaming
    private static void ParryPostfix(CharUpdate __instance, Character ___character)
    {
        __instance.parryFrame = Player(___character, "parry.Parry_Window", __instance.parryFrame);
    }

    [HarmonyPatch]
    public static class RunSpeedPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CharUpdate), "Jump");
            yield return AccessTools.Method(typeof(CharUpdateAnim), "Update");
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code, MethodBase original)
        {
            var source = code.ToList();
            var result = new List<CodeInstruction>();
            var found = false;
            foreach (var instruction in source)
            {
                result.Add(instruction);
                if (!(instruction.operand is MethodInfo method) || method.Name != "GetRunSpeed") continue;
                result.AddRange(LoadField(original, "character"));
                result.Add(new CodeInstruction(OpCodes.Call, Getter(nameof(RunSpeed))));
                found = true;
            }
            if (!found)
                RuleStore.Log?.Invoke("[Rules] GetRunSpeed call not found in " + original.Name + ". Keeping vanilla.");
            return result;
        }
    }
}
