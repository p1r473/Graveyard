using System;
using System.Collections.Generic;
using HDT.Plugins.Graveyard;

public static class ShudderwockDeckCountTests
{
    private static KeyValuePair<string, int> Card(string id, int count) { return new KeyValuePair<string, int>(id, count); }
    private static void Check(int expected, params KeyValuePair<string, int>[] cards)
    {
        int actual = ShudderwockDeckCount.Remaining(cards);
        if (actual != expected) throw new Exception("Remaining Shudderwocks: expected " + expected + ", got " + actual);
    }
    public static int Run()
    {
        Check(0);
        Check(1, Card("GIL_820", 1));
        Check(4, Card("GIL_820", 1), Card("GIL_820", 3));
        Check(2, Card("GIL_820", 2));
        Check(0, Card("GIL_820", 0));
        Check(3, Card("CORE_GIL_820", 2), Card("VAN_GIL_820", 1));
        Check(1, Card("GIL_820", 1), Card("OTHER", 15), Card("GIL_820", -1));
        return 7;
    }
}
