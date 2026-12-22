using System;
using System.Collections.Generic;
using System.Linq;

namespace HDT.Plugins.Graveyard
{
    internal static class ShudderwockDeckCount
    {
        internal static bool IsShudderwock(string id) { return CardEffectRules.BaseId(id) == "GIL_820"; }

        internal static int Remaining(IEnumerable<KeyValuePair<string, int>> inDeck)
        {
            return inDeck.Where(card => IsShudderwock(card.Key)).Sum(card => Math.Max(0, card.Value));
        }
    }
}
