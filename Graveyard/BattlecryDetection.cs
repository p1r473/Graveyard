using HearthDb.Enums;
using Hearthstone_Deck_Tracker;
using Hearthstone_Deck_Tracker.Hearthstone;
using Hearthstone_Deck_Tracker.Utility.Logging;
using System.Linq;
using static HearthDb.CardIds.Collectible;

namespace HDT.Plugins.Graveyard
{
    internal static class BattlecryDetection
    {
        private const string TwinModule = "TOY_330t97";

        private static bool IsZilliax(Card card)
        {
            return card != null && (card.Id == Neutral.ZilliaxDeluxe3000
                || card.ZilliaxCustomizableCosmeticModule);
        }

        private static bool IsBattlecryModule(Card module)
        {
            return module != null && (module.Id == TwinModule ||
                (module.ZilliaxCustomizableFunctionalModule &&
                 module.Mechanics?.Contains("Battlecry") == true));
        }

        internal static bool HasBattlecry(Card card)
        {
            if (card == null)
                return false;

            if (!IsZilliax(card))
                return card.Mechanics?.Contains("Battlecry") == true;

            var game = Core.Game;
            var player = game.Player;
            // HDT appends the entity before dispatching OnPlayerPlay. The
            // event's card and the played entity may use different art IDs.
            var entity = player.CardsPlayedThisMatch.LastOrDefault();
            var matches = entity != null && (entity.CardId == card.Id ||
                IsZilliax(entity.Card) || entity.Info.LatestCardId == card.Id);

            if (matches && entity.HasTag(GameTag.BATTLECRY))
                return Trace(card, entity.CardId, true, "live battlecry tag");

            if (matches)
            {
                // Inspect module evidence on this exact played entity. Do not
                // treat a Twin cosmetic artwork or somebody else's Zilliax
                // as proof of a Battlecry.
                var modules = game.Entities.Values
                    .Where(e => e.GetTag(GameTag.ATTACHED) == entity.Id)
                    .Select(e => e.Card)
                    .Where(c => c != null && (c.Id == TwinModule || c.ZilliaxCustomizableFunctionalModule))
                    .GroupBy(c => c.Id).Select(g => g.First()).ToList();

                if (modules.Any(IsBattlecryModule))
                    return Trace(card, entity.CardId, true, "attached functional module");
                if (modules.Count >= 2)
                    return Trace(card, entity.CardId, false, "attached modules without battlecry");
            }

            // Use the original deck configuration only when the entity is
            // actually from our deck. The live sideboard display may remove
            // entries, so use ActiveDeckVersion.Sideboards, not that display.
            if ((matches && !entity.Info.Created && !entity.Info.Stolen
                 && entity.Info.OriginalController == player.Id) || game.IsInMenu)
            {
                var sideboard = DeckList.Instance.ActiveDeckVersion?.Sideboards?
                    .FirstOrDefault(s => s.OwnerCardId == Neutral.ZilliaxDeluxe3000);
                if (sideboard != null)
                {
                    var modules = sideboard.Cards.Where(c => c != null &&
                        (c.Id == TwinModule || c.ZilliaxCustomizableFunctionalModule)).ToList();
                    if (modules.Any(IsBattlecryModule))
                        return Trace(card, entity?.CardId, true, "deck functional module");
                    if (modules.Count >= 2)
                        return Trace(card, entity?.CardId, false, "deck modules without battlecry");
                }
            }

            return Trace(card, entity?.CardId, false, matches
                ? "no battlecry evidence" : "no matching played entity");
        }


        internal static string GetEnglishBattlecryText(Card card)
        {
            if (card == null) return "";
            if (!IsZilliax(card)) return card.EnglishText ?? "";
            var game = Core.Game;
            var player = game.Player;
            var entity = player.CardsPlayedThisMatch.LastOrDefault();
            var matches = entity != null && (entity.CardId == card.Id ||
                IsZilliax(entity.Card) || entity.Info.LatestCardId == card.Id);
            if (matches)
            {
                var attached = game.Entities.Values
                    .Where(e => e.GetTag(GameTag.ATTACHED) == entity.Id)
                    .Select(e => e.Card)
                    .Where(c => c != null && (c.Id == TwinModule || c.ZilliaxCustomizableFunctionalModule))
                    .Where(IsBattlecryModule).ToList();
                if (attached.Count > 0)
                    return string.Join(" ", attached.Select(c => c.EnglishText));
            }
            if ((matches && !entity.Info.Created && !entity.Info.Stolen
                 && entity.Info.OriginalController == player.Id) || game.IsInMenu)
            {
                var sideboard = DeckList.Instance.ActiveDeckVersion?.Sideboards?
                    .FirstOrDefault(s => s.OwnerCardId == Neutral.ZilliaxDeluxe3000);
                if (sideboard != null)
                    return string.Join(" ", sideboard.Cards.Where(IsBattlecryModule).Select(c => c.EnglishText));
            }
            return card.EnglishText ?? "";
        }

        private static bool Trace(Card card, string entityCardId, bool result, string reason)
        {
            Log.Info($"Graveyard Zilliax battlecry: card={card.Id}, entity={entityCardId}, result={result}, reason={reason}");
            return result;
        }
    }
}

