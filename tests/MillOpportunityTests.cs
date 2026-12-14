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
    public static int Run()
    {
        count = 0;
        var m = new MillOpportunity();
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
        Check("Shudderwock not guaranteed", m.Evaluate(macaw,9,10,3,true,true),false);
        m.RecordPlay("EX1_014",true);
        m.Reset();
        Check("match reset", m.Evaluate(macaw,9,10,3,true,true),false);
        Check("mana includes temp", MillOpportunity.AvailableMana(4,2,1)==3,true);
        Check("overload clamped", MillOpportunity.AvailableMana(1,2,0)==0,true);
        return count;
    }
}
