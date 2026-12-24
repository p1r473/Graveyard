using System;
using System.Collections.Generic;
using HDT.Plugins.Graveyard;

public static class DeckCopyCountTests
{
    private static int count;
    private static KeyValuePair<string, int> Card(string id, int value) { return new KeyValuePair<string, int>(id, value); }
    private static void Check(string id, int expected, params KeyValuePair<string, int>[] cards)
    {
        var result = DeckCopyCount.RemainingByCardId(cards);
        int actual;
        result.TryGetValue(CardEffectRules.BaseId(id), out actual);
        if (actual != expected) throw new Exception(id + ": expected " + expected + ", got " + actual);
        count++;
    }
    public static int Run()
    {
        Check("ANY", 0);
        Check("AV_255", 8, Card("AV_255", 8));
        Check("GIL_820", 5, Card("GIL_820", 1), Card("GIL_820", 4));
        Check("AV_255", 7, Card("AV_255", 3), Card("AV_255", 4), Card("GIL_820", 5));
        Check("X", 6, Card("CORE_X", 2), Card("VAN_X", 1), Card("X", 3));
        Check("X", 2, Card("X", -5), Card("X", 2));
        Check("X", 0, Card("X", 0));
        Check("X", 1, Card("X", 1));
        Check("X", 2, Card(null, 5), Card("", 7), Card("X", 2));
        Check("TOY_330t11", 3, Card("TOY_330t11", 3));
        Check("B", 0, Card("A", 5));
        return count;
    }
}
