using HearthDb.Enums;
using Hearthstone_Deck_Tracker;
using Hearthstone_Deck_Tracker.Hearthstone;
using Hearthstone_Deck_Tracker.Utility.Logging;
using System.Collections.Generic;
using System.Linq;
using static HearthDb.CardIds.Collectible;

namespace HDT.Plugins.Graveyard
{
    internal static class ZilliaxDisplayCost
    {
        private static bool IsZilliax(Card card)
        {
            return card != null && (card.Id == Neutral.ZilliaxDeluxe3000
                || card.ZilliaxCustomizableCosmeticModule);
        }

        internal static Card Resolve(Card card)
        {
            if (!IsZilliax(card)) return card;
            var game = Core.Game;
            var player = game.Player;
            var entity = player.CardsPlayedThisMatch.LastOrDefault();
            var matches = entity != null && (entity.CardId == card.Id
                || IsZilliax(entity.Card) || entity.Info.LatestCardId == card.Id);

            if (matches)
            {
                var attached = game.Entities.Values
                    .Where(e => e.GetTag(GameTag.ATTACHED) == entity.Id)
                    .Select(e => e.Card);
                var resolved = WithModuleCost(card, attached);
                if (resolved != card) return Trace(resolved, "attached functional modules");
            }

            if ((matches && !entity.Info.Created && !entity.Info.Stolen
                 && entity.Info.OriginalController == player.Id) || game.IsInMenu)
            {
                var sideboard = DeckList.Instance.ActiveDeckVersion?.Sideboards?
                    .FirstOrDefault(s => s.OwnerCardId == Neutral.ZilliaxDeluxe3000);
                if (sideboard != null)
                {
                    var resolved = WithModuleCost(card, sideboard.Cards);
                    if (resolved != card) return Trace(resolved, "deck functional modules");
                }
            }
            return card;
        }

        private static Card WithModuleCost(Card card, IEnumerable<Card> candidates)
        {
            var modules = candidates.Where(c => c != null && c.ZilliaxCustomizableFunctionalModule)
                .GroupBy(c => c.Id).Select(group => group.First()).ToList();
            // A complete Zilliax configuration has two functional modules.
            // One observed attachment is insufficient evidence for its cost.
            if (modules.Count != 2) return card;
            var result = (Card)card.Clone();
            result.Cost = modules.Sum(module => module.Cost);
            return result;
        }

        private static Card Trace(Card card, string source)
        {
            Log.Info("Graveyard Zilliax display cost: " + card.Cost + ", source=" + source);
            return card;
        }
    }
}
