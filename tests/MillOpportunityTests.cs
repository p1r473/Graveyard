using System;
using System.Collections.Generic;
using HDT.Plugins.Graveyard;

public static class MillOpportunityTests
{
    private static int count;
    private static KeyValuePair<string,int> Card(string id, int cost)
        => new KeyValuePair<string,int>(id,cost);
    private static void Check(string name, bool actual, bool expected)
    {
        if (actual != expected) throw new Exception(name + ": expected " + expected + ", got " + actual);
        count++;
    }
    private static CardEffectProfile Resolve(string id)
    {
        switch (CardEffectRules.BaseId(id))
        {
            case "ETC_425": return CardEffectRules.Analyze("Battlecry: Add two 3/3 Bots to your opponent's hand.", true);
            case "EX1_014": return CardEffectRules.Analyze("Battlecry: Give your opponent 2 Bananas.", true);
            case "DED_509": return CardEffectRules.Analyze("Battlecry: Repeat the last Battlecry you played.", true);
            case "GIL_820": return CardEffectRules.Analyze("Battlecry: Repeat all other Battlecries from cards you played this game.", true);
            case "FUTURE_GIVER": return CardEffectRules.Analyze("Battlecry: Give your opponent 3 Future Tokens.", true);
            case "COIN": return CardEffectRules.Analyze("Battlecry: Give your opponent a Coin.", true);
            case "CURSE": return CardEffectRules.Analyze("Give your opponent an Abyssal Curse.", false);
            case "DRAW": return CardEffectRules.Analyze("Each player draws 2 cards.", false);
            case "COMPOSITE": return CardEffectRules.Analyze("Battlecry: Give your opponent a Coin. Repeat all other Battlecries from cards you played this game.", true);
            default: return CardEffectRules.Analyze("", true);
        }
    }
    public static int Run()
    {
        count = 0;
        var m = new MillOpportunity(Resolve);
        var pozzik = new[]{Card("ETC_425",4)};
        var mukla = new[]{Card("CORE_EX1_014",3)};
        var macaw = new[]{Card("DED_509",3)};
        Check("Pozzik fills 8/10", m.Evaluate(pozzik,8,10,4,true,true),true);
        Check("Mukla fills 9/10", m.Evaluate(mukla,9,10,3,true,true),true);
        Check("not enough mana", m.Evaluate(pozzik,8,10,3,true,true),false);
        Check("discounted zero cost", m.Evaluate(new[]{Card("ETC_425",0)},9,10,0,true,true),true);
        Check("not enough enemy cards", m.Evaluate(pozzik,7,10,4,true,true),false);
        Check("already full", m.Evaluate(pozzik,10,10,4,true,true),false);
        Check("larger hand size 8/12", m.Evaluate(pozzik,8,12,4,true,true),false);
        Check("larger hand size 10/12", m.Evaluate(mukla,10,12,3,true,true),true);
        Check("larger hand size 11/12", m.Evaluate(mukla,11,12,3,true,true),true);
        Check("enemy turn preview affordable", m.Evaluate(pozzik,8,10,MillOpportunity.NextTurnMana(3,10,0),true,true),true);
        Check("enemy turn preview unaffordable", m.Evaluate(pozzik,8,10,MillOpportunity.NextTurnMana(2,10,0),true,true),false);
        Check("enemy turn Mukla after all mana spent", m.Evaluate(mukla,9,10,MillOpportunity.NextTurnMana(11,11,0),true,true),true);
        Check("enemy turn overload prevents preview", m.Evaluate(pozzik,8,10,MillOpportunity.NextTurnMana(3,10,1),true,true),false);
        Check("enemy turn preview at custom mana cap", MillOpportunity.NextTurnMana(11,11,0)==11,true);
        Check("enemy turn preview at normal mana cap", MillOpportunity.NextTurnMana(10,10,0)==10,true);
        Check("enemy turn preview with missing cap", MillOpportunity.NextTurnMana(9,0,0)==10,true);
        Check("enemy turn overload clamped", MillOpportunity.NextTurnMana(0,10,3)==0,true);
        Check("board full", m.Evaluate(pozzik,8,10,4,false,true),false);
        Check("enemy deck empty", m.Evaluate(pozzik,8,10,4,true,false),false);
        Check("card not held", m.Evaluate(new KeyValuePair<string,int>[0],8,10,4,true,true),false);
        Check("Macaw without relevant history", m.Evaluate(macaw,9,10,3,true,true),false);
        m.RecordPlay("EX1_014",true);
        Check("Macaw repeats Mukla", m.Evaluate(macaw,8,10,3,true,true),true);
        m.RecordPlay("OTHER",false);
        Check("nonbattlecry preserves history", m.Evaluate(macaw,8,10,3,true,true),true);
        m.RecordPlay("DED_509",true);
        Check("Macaw chain", m.Evaluate(macaw,8,10,3,true,true),true);
        Check("Macaw unaffordable", m.Evaluate(macaw,8,10,2,true,true),false);
        m.RecordPlay("ETC_425",true);
        Check("Macaw repeats Pozzik", m.Evaluate(macaw,9,10,3,true,true),true);
        m.RecordPlay("TOY_330",true);
        Check("Zilliax battlecry supersedes", m.Evaluate(macaw,9,10,3,true,true),false);
        m.RecordPlay("EX1_014",true);
        m.RecordPlay("GIL_820",true);
        Check("Macaw repeats giving Shudderwock", m.Evaluate(macaw,9,10,3,true,true),true);
        m.RecordPlay("EX1_014",true);
        m.Reset();
        Check("match reset", m.Evaluate(macaw,9,10,3,true,true),false);
        Check("mana includes temp", MillOpportunity.AvailableMana(4,2,1)==3,true);
        Check("overload clamped", MillOpportunity.AvailableMana(1,2,0)==0,true);
        var shudder = new[]{Card("GIL_820", 9)};
        m.Reset();
        Check("Shudderwock without history", m.Evaluate(shudder,9,10,9,true,true),false);
        m.RecordPlay("EX1_014",true);
        m.RecordPlay("OTHER",true);
        Check("Shudderwock includes older giver", m.Evaluate(shudder,8,10,9,true,true),true);
        Check("Shudderwock unaffordable", m.Evaluate(shudder,8,10,8,true,true),false);
        m.RecordPlay("COIN",true);
        Check("Shudderwock sums recorded gifts", m.Evaluate(shudder,7,10,9,true,true),true);
        m.RecordPlay("GIL_820",true);
        m.RecordPlay("GIL_820",true);
        Check("replays do not inflate history", m.Evaluate(shudder,6,10,9,true,true),false);
        Check("generic giver beyond old ids", m.Evaluate(new[]{Card("FUTURE_GIVER",4)},7,10,4,true,true),true);
        Check("one gift cannot fill two slots", m.Evaluate(new[]{Card("COIN",2)},8,10,2,true,true),false);
        Check("one gift fills one slot", m.Evaluate(new[]{Card("COIN",2)},9,10,2,true,true),true);
        Check("spell works with full board", m.Evaluate(new[]{Card("CURSE",3)},9,10,3,false,true),true);
        Check("draw spell with full board", m.Evaluate(new[]{Card("DRAW",2)},8,10,2,false,2,10),true);
        Check("draw needs enough deck cards", m.Evaluate(new[]{Card("DRAW",2)},8,10,2,false,1,10),false);
        m.Reset();
        m.RecordPlay("CURSE",false);
        Check("spells not Shudderwock history", m.Evaluate(shudder,9,10,9,true,true),false);
        var composite = new[]{Card("COMPOSITE", 4)};
        Check("replay card includes own gift", m.Evaluate(composite,9,10,4,true,true),true);
        m.RecordPlay("EX1_014",true);
        Check("replay card includes own and previous gifts", m.Evaluate(composite,7,10,4,true,true),true);
        m.RecordPlay("COMPOSITE",true);
        Check("last composite replay", m.Evaluate(macaw,7,10,3,true,true),true);
        Check("composite records only own contribution", m.Evaluate(shudder,6,10,9,true,true),false);
        return count;
    }
}

