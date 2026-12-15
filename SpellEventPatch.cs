using System;
using System.Collections.Generic;
using System.Linq;
using Common;
using HarmonyLib;
using Microsoft.Xna.Framework;
using ProjectMage;
using ProjectMage.character;

namespace SaS2Resalter;

/// <summary>
/// Schedules tick and expire events for cast spell scripts. Cast events run synchronously in
/// SpellScriptPatch; active instances tick each game update while the caster is alive and run
/// expire once when the caster dies or disappears.
/// </summary>
[HarmonyPatch]
public static class SpellEventPatch
{
    private sealed class Instance
    {
        public int OwnerId;
        public GraphScriptDef Graph;
        public SpellScriptDef Legacy;
        public bool Expired;
    }

    private static readonly List<Instance> Instances = new List<Instance>();

    public static void Register(Character c, GraphScriptDef graph, SpellScriptDef legacy)
    {
        bool scheduled = false;
        if (graph != null)
            scheduled = graph.Graph.Nodes.Values.Any(n => n.Kind == "event_tick" || n.Kind == "event_expire");
        else if (legacy != null)
            scheduled = legacy.Tick.Count > 0 || legacy.Expire.Count > 0;
        if (!scheduled) return;
        Instances.Add(new Instance { OwnerId = c.ID, Graph = graph, Legacy = legacy });
        if (Instances.Count > 64) Instances.RemoveAt(0);
    }

    public static void Clear()
    {
        Instances.Clear();
    }

    [HarmonyPatch(typeof(Game1), "Update", typeof(GameTime))]
    [HarmonyPostfix]
    private static void UpdatePostfix()
    {
        if (Instances.Count == 0) return;
        var snapshot = Instances.ToArray();
        foreach (var inst in snapshot)
        {
            Character c = inst.OwnerId >= 0 && CharMgr.character != null && inst.OwnerId < CharMgr.character.Length
                ? CharMgr.character[inst.OwnerId]
                : null;
            if (c == null || !c.exists)
            {
                Instances.Remove(inst);
                continue;
            }
            bool dead = c.hp <= 0f;
            if (dead)
            {
                if (!inst.Expired)
                {
                    inst.Expired = true;
                    Run(inst, c, "expire");
                }
                Instances.Remove(inst);
                continue;
            }
            Run(inst, c, "tick");
        }
    }

    private static void Run(Instance inst, Character c, string eventName)
    {
        try
        {
            var host = new SaS2SpellHost(c, null, c.loc, new Common.Vector2(c.face > 0 ? 1f : -1f, 0f));
            if (inst.Graph != null)
                new GraphVm(inst.Graph, host).RunEvent(eventName);
            else
                new ScriptVm(inst.Legacy, host).RunEvent(eventName);
        }
        catch (Exception ex)
        {
            Plugin.Instance.Log.LogError("[SpellScript] " + eventName + " failed: " + ex.Message);
            Instances.Remove(inst);
        }
    }
}
