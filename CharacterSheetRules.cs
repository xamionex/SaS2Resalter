using System.Collections.Generic;

namespace SaS2Resalter;

/// <summary>Player constants from rules/charactersheet.json, keyed "group.field".</summary>
public sealed class CharacterSheetRules
{
    private readonly struct Range
    {
        public readonly float Min;
        public readonly float Max;

        public Range(float min, float max)
        {
            Min = min;
            Max = max;
        }
    }

    private static readonly Range Any = new(0f, 1000000f);
    private static readonly Range Ratio = new(0f, 1f);
    private static readonly Range Positive = new(0.001f, 1000000f);

    private static readonly Dictionary<string, Range> Fields = new()
    {
        { "charStats.health", Any },
        { "charStats.stamina", Any },
        { "charStats.focus", Any },
        { "charStats.equipload", Any },
        { "scalingRules.Stats_Softcap", Any },
        { "scalingRules.Stats_SoftcapRatio", Any },
        { "scalingRules.healthPerVit", Any },
        { "stamina.Regen", Any },
        { "mobility.RunSpeed_BaseSpeed", Any },
        { "parry.Parry_Window", Any },
        { "deathRespawn.Death_XPLossRatio", Ratio },
        { "deathRespawn.Death_SilverLossRatio", Ratio },
        { "shop.SellRatio", Any },
        { "fallDamage.fall_Threshold", Any },
        { "fallDamage.fall_Divisor", Positive }
    };

    private readonly Dictionary<string, float> _values = new();

    public static CharacterSheetRules Parse(Dictionary<string, object> data)
    {
        var groups = RuleJson.RequireObject(data, "groups");
        var rules = new CharacterSheetRules();
        foreach (var pair in Fields)
        {
            var dot = pair.Key.IndexOf('.');
            var group = MiniJson.AsObject(MiniJson.Field(groups, pair.Key.Substring(0, dot)));
            var value = RuleJson.Number(group, pair.Key.Substring(dot + 1));
            if (value >= pair.Value.Min && value <= pair.Value.Max) rules._values[pair.Key] = value.Value;
        }
        return rules;
    }

    public float? Get(string key) => _values.TryGetValue(key, out var value) ? value : (float?)null;
}
