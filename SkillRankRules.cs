using System.Collections.Generic;

namespace SaS2Resalter;

/// <summary>Stat node max rank from skilltree_ext.json, keyed by node name or "name@index".</summary>
public sealed class SkillRankRules
{
    public const int Highest = 99;

    private readonly Dictionary<string, int> _byName = new();
    private readonly Dictionary<int, KeyValuePair<string, int>> _byIndex = new();

    public static SkillRankRules Parse(Dictionary<string, object> data)
    {
        var rules = new SkillRankRules();
        foreach (var pair in RuleJson.RequireObject(data, "nodes"))
        {
            var max = RuleJson.Number(MiniJson.AsObject(pair.Value), "max_level");
            if (!(max >= 1f && max <= Highest)) continue;
            var at = pair.Key.LastIndexOf('@');
            if (at > 0 && int.TryParse(pair.Key.Substring(at + 1), out var index))
                rules._byIndex[index] = new KeyValuePair<string, int>(pair.Key.Substring(0, at), (int)max.Value);
            else
                rules._byName[pair.Key] = (int)max.Value;
        }
        return rules;
    }

    /// <summary>The configured max rank of a node, or null to keep the game's.</summary>
    public int? Max(string name, int index)
    {
        if (name == null) return null;
        if (_byIndex.TryGetValue(index, out var entry) && entry.Key == name) return entry.Value;
        return _byName.TryGetValue(name, out var max) ? max : (int?)null;
    }
}
