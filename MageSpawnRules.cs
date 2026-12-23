using System.Collections.Generic;

namespace SaS2Resalter;

/// <summary>Mage replacements per mission slot from rules/magespawns.json.</summary>
public sealed class MageSpawnRules
{
    public sealed class Slot
    {
        public string Mage;
        public string Objective;
        public int? Tier;
        public bool Off;

        /// <summary>Mission target flag to its wanted state. Flags that are not listed keep their vanilla state.</summary>
        public readonly Dictionary<int, bool> Flags = new();
    }

    public sealed class MissionEntry
    {
        public string Title;
        public string Description;
        public readonly Dictionary<int, Slot> Slots = new();
    }

    /// <summary>The network packets carry the tier in one byte.</summary>
    private const int MaxTier = 255;

    private static readonly Dictionary<string, int> FlagNames = new()
    {
        { "ambush_summon", 21 },
        { "ambush_rage", 22 },
        { "eye_seeker", 34 },
        { "heart_seeker", 35 },
    };

    public readonly Dictionary<string, MissionEntry> Missions = new();

    /// <summary>Mage name to the mage whose minions it summons.</summary>
    public readonly Dictionary<string, string> MinionsFrom = new();

    public readonly List<string> Errors = new();

    public static MageSpawnRules Parse(Dictionary<string, object> data)
    {
        var rules = new MageSpawnRules();
        foreach (var pair in Entries(data, "missions"))
        {
            var source = MiniJson.AsObject(pair.Value);
            if (source == null)
            {
                rules.Errors.Add("magespawns " + pair.Key + ": expected an object");
                continue;
            }
            var mission = new MissionEntry { Title = Text(source, "title"), Description = Text(source, "description") };
            foreach (var target in Entries(source, "targets"))
            {
                var entry = MiniJson.AsObject(target.Value);
                if (entry == null || !int.TryParse(target.Key, out var index) || index < 0)
                {
                    rules.Errors.Add("magespawns " + pair.Key + ": invalid target " + target.Key);
                    continue;
                }
                mission.Slots[index] = ParseSlot(entry);
            }
            rules.Missions[pair.Key] = mission;
        }
        foreach (var pair in Entries(data, "minions_from"))
            if (pair.Value is string source && source.Length > 0) rules.MinionsFrom[pair.Key] = source;
        return rules;
    }

    private static Slot ParseSlot(Dictionary<string, object> entry)
    {
        var slot = new Slot
        {
            Mage = Text(entry, "mage"),
            Objective = Text(entry, "objective"),
            Off = MiniJson.Bool(MiniJson.Field(entry, "off")),
        };
        if (MiniJson.Field(entry, "tier") is double tier)
            slot.Tier = tier < 0 ? 0 : tier > MaxTier ? MaxTier : (int)tier;
        foreach (var flag in FlagNames)
            if (MiniJson.Field(entry, flag.Key) is bool wanted) slot.Flags[flag.Value] = wanted;
        return slot;
    }

    private static Dictionary<string, object> Entries(Dictionary<string, object> data, string key)
    {
        return MiniJson.AsObject(MiniJson.Field(data, key)) ?? new Dictionary<string, object>();
    }

    private static string Text(Dictionary<string, object> data, string key)
    {
        var text = MiniJson.Str(MiniJson.Field(data, key));
        return text.Length == 0 ? null : text;
    }
}
