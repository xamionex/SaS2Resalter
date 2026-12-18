using System;
using System.Collections.Generic;

namespace SaS2Resalter;

/// <summary>
/// Upgrade material groups from rules/lootupgrades.json. materials[n] applies to the upgrade from +n to +n+1.
/// Groups listing an item win over groups with no items, which apply to every upgradeable item.
/// </summary>
public sealed class UpgradeRules
{
    private sealed class Level
    {
        public string Material;
        public int Count;
    }

    private sealed class Group
    {
        public readonly List<Level> Levels = new();
        public readonly HashSet<string> Items = new(StringComparer.Ordinal);
        public bool Global;
    }

    private readonly List<Group> _groups = new();

    public static UpgradeRules Parse(Dictionary<string, object> data)
    {
        var groups = RuleJson.RequireObject(data, "groups");
        var names = new List<string>(groups.Keys);
        names.Sort(StringComparer.Ordinal);
        var rules = new UpgradeRules();
        foreach (var name in names)
        {
            var source = MiniJson.AsObject(groups[name]);
            var materials = MiniJson.AsArray(MiniJson.Field(source, "materials"));
            if (materials == null || materials.Count == 0) continue;
            var group = new Group();
            foreach (var entry in materials)
            {
                var obj = MiniJson.AsObject(entry);
                var count = MiniJson.Field(obj, "req_count") ?? MiniJson.Field(obj, "reqCount") ?? 1.0;
                group.Levels.Add(new Level
                {
                    Material = MiniJson.Str(MiniJson.Field(obj, "name")),
                    Count = count is double number && number > 0 && number < 1000 ? (int)number : 0
                });
            }
            var items = MiniJson.AsArray(MiniJson.Field(source, "items"));
            group.Global = items == null || items.Count == 0;
            if (items != null)
                foreach (var item in items)
                    group.Items.Add(MiniJson.Str(item));
            rules._groups.Add(group);
        }
        return rules;
    }

    /// <summary>Material item name, or null to keep the vanilla material.</summary>
    public string Material(string item, int level)
    {
        var entry = Find(item, level);
        return string.IsNullOrEmpty(entry?.Material) ? null : entry.Material;
    }

    /// <summary>Material count, or 0 to keep the vanilla count.</summary>
    public int Count(string item, int level) => Find(item, level)?.Count ?? 0;

    private Level Find(string item, int level)
    {
        var group = _groups.Find(g => g.Items.Contains(item)) ?? _groups.Find(g => g.Global);
        if (group == null || level < 0 || level >= group.Levels.Count) return null;
        return group.Levels[level];
    }
}
