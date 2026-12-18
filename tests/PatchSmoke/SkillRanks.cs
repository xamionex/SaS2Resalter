using Chronicler.skilltree;
using HarmonyLib;
using ProjectMage.player;
using SaS2Resalter;

internal static partial class Program
{
    private static void SkillRankCases(Harmony harmony)
    {
        var node = Blank<SkillNode>();
        node.name = "str_node";
        node.type = 0;
        node.cost = 1;
        node.ID = 0;
        node.parent = new[] { -1, -1 };
        SkillTree.nodes = new[] { node };
        var stats = Blank<PlayerStats>();
        stats.treeUnlocks = new int[500];
        stats.classUnlocks = new[] { -1, -1, -1 };
        bool Can(int rank)
        {
            stats.treeUnlocks[0] = rank;
            return SkillTree.GetCanUnlock(node, stats, true, false);
        }

        Check(Can(4) && !Can(5), "vanilla rank limit");
        Patch(harmony, typeof(SkillRankPatch));
        Check(Can(4) && !Can(5), "vanilla rank limit without rules");
        Write("skilltree_ext.json", "{\"nodes\":{\"str_node\":{\"max_level\":8}}}");
        Check(Can(7) && !Can(8), "raised rank limit");
        Write("skilltree_ext.json", "{\"nodes\":{\"str_node\":{\"max_level\":2}}}");
        Check(Can(1) && !Can(2) && !Can(5), "lowered rank limit");
        Delete("skilltree_ext.json");
        Check(Can(4) && !Can(5), "vanilla rank limit restored");
    }
}
