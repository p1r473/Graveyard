using HearthDb.Enums;
using System.Collections.Generic;
using Card = Hearthstone_Deck_Tracker.Hearthstone.Card;

namespace HDT.Plugins.Graveyard
{
    internal static class CardEffectCatalog
    {
        private static readonly Dictionary<string, CardEffectProfile> Cache = new Dictionary<string, CardEffectProfile>();

        internal static bool IsUtility(string id)
        {
            id = CardEffectRules.BaseId(id);
            return id == "GIL_815" || id == "ETC_087" || id == "GIL_622" || id == "DRG_064";
        }

        internal static bool IsOpponentUtility(string id)
        {
            return CardEffectRules.BaseId(id) == "EDR_000";
        }

        internal static CardEffectProfile Describe(string id)
        {
            if (string.IsNullOrEmpty(id)) return new CardEffectProfile();
            CardEffectProfile profile;
            if (Cache.TryGetValue(id, out profile)) return profile;
            HearthDb.Card data;
            if (!HearthDb.Cards.All.TryGetValue(id, out data)) return new CardEffectProfile();
            profile = CardEffectRules.Analyze(data.GetLocText(Locale.enUS), data.Type == CardType.MINION);
            Cache[id] = profile;
            return profile;
        }

        internal static CardEffectProfile DescribePlayed(Card card)
        {
            return CardEffectRules.Analyze(BattlecryDetection.GetEnglishBattlecryText(card), card.Type == "Minion");
        }
    }
}
