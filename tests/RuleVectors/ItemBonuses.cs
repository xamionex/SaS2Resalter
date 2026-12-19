using System.Collections.Generic;
using SaS2Resalter;

internal static partial class Program
{
    private static void ItemBonusTests()
    {
        var rules = ItemBonusRules.Parse(MiniJson.AsObject(MiniJson.Parse(
            "{\"items\":{\"ring\":{\"affixes\":[{\"eid\":\"ADD_MAX_HP\",\"value\":\"lvl * 2\"},{\"eid\":\"MULT_ALL_TYPE_ATK\",\"value\":\"0.1\"}," +
            "{\"eid\":\"MULT_STAM_COST\",\"value\":\"-0.25\"},{\"eid\":\"NONE\",\"value\":\"1\"},{\"eid\":\"MULT_NOT_A_BONUS\",\"value\":\"1\"}," +
            "{\"eid\":\"ADD_MAX_SP\",\"value\":\"xhp\"}]},\"helm\":{\"affixes\":[{\"eid\":\"ADD_MAX_HP\",\"value\":\"5\"}," +
            "{\"eid\":\"ADD_ELEM_DEF\",\"value\":\"3\"}]},\"plain\":{\"fields\":{\"x\":1}}}}")));
        var context = new Dictionary<string, double> { { "lvl", 10 } };
        var worn = new List<string> { "ring", "helm" };
        Check(rules.Has("ring") && !rules.Has("plain") && !rules.Has(null), "items with bonuses");
        Check(rules.Total(worn, 13, context) == 25f, "items add up and expressions evaluate");
        Check(rules.Total(worn, 0, context) == 10f && rules.Total(worn, 26, context) == 10f && rules.Total(worn, 34, context) == 10f, "all damage");
        Check(rules.Total(worn, 3, context) == 25f, "negative stamina cost is a reduction");
        Check(rules.Total(worn, 19, context) == 3f && rules.Total(worn, 21, context) == 0f, "elemental defense");
        Check(rules.Total(worn, 15, context) == 0f, "derived keyword rejected");
        Check(rules.Errors.Count == 2, "unsupported id and keyword reported");
        var triggers = ItemBonusRules.Parse(MiniJson.AsObject(MiniJson.Parse(
            "{\"items\":{\"ring\":{\"affixes\":[{\"eid\":\"ADD_HP_KILL\",\"value\":\"3\"},{\"eid\":\"ADD_SP_HIT_PERCENT\",\"value\":\"0.5\"}," +
            "{\"eid\":\"ADD_POISON_GETHIT\",\"value\":\"2\"},{\"eid\":\"ADD_GOLD_PARRY\",\"value\":\"1\"}]}}}")));
        var ring = new List<string> { "ring" };
        Check(triggers.Errors.Count == 0, "trigger ids are known");
        Check(triggers.Total(ring, ItemBonusRules.Field(ItemBonusRules.Trigger.Kill, ItemBonusRules.Gain.Health), context) == 3f, "kill heal");
        Check(triggers.Total(ring, ItemBonusRules.Field(ItemBonusRules.Trigger.Hit, ItemBonusRules.Gain.StaminaPercent), context) == 0.5f, "hit percent");
        Check(triggers.UsesAny(ItemBonusRules.Trigger.GetHit) && triggers.UsesAny(ItemBonusRules.Trigger.Parry) && !triggers.UsesAny(ItemBonusRules.Trigger.Block), "used triggers");
        Check(ItemBonusRules.Apply(16, 30f, 90f) == 100f, "reduction cap");
        Check(ItemBonusRules.Apply(0, 0f, -500f) == -100f, "multiplier floor");
        Check(ItemBonusRules.Apply(18, 5f, -500f) == -495f && ItemBonusRules.Apply(16, 30f, 0f) == 30f, "flat and unchanged");
    }
}
