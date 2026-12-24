using System;
using System.Collections.Generic;
using System.Linq;

namespace HDT.Plugins.Graveyard
{
    internal static class DeckCopyCount
    {
        internal static Dictionary<string, int> RemainingByCardId(IEnumerable<KeyValuePair<string, int>> cards)
        {
            return cards.Where(card => !string.IsNullOrEmpty(card.Key))
                .GroupBy(card => CardEffectRules.BaseId(card.Key))
                .ToDictionary(group => group.Key, group => group.Sum(card => Math.Max(0, card.Value)));
        }
    }
}
