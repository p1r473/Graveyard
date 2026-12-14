using System;
using System.Collections.Generic;
using System.Linq;

namespace HDT.Plugins.Graveyard
{
    internal sealed class MillOpportunity
    {
        private const string Pozzik = "ETC_425";
        private const string Mukla = "EX1_014";
        private const string Macaw = "DED_509";
        private bool _lastAddsCards;

        private static string BaseId(string id)
        {
            if (id != null && (id.StartsWith("CORE_") || id.StartsWith("VAN_")))
                return id.Substring(id.IndexOf('_') + 1);
            return id;
        }

        private static bool IsHandFiller(string id)
        {
            id = BaseId(id);
            return id == Pozzik || id == Mukla;
        }

        internal void Reset()
        {
            _lastAddsCards = false;
        }

        internal void RecordPlay(string cardId, bool isBattlecry)
        {
            cardId = BaseId(cardId);
            if (IsHandFiller(cardId))
                _lastAddsCards = true;
            else if (cardId != Macaw && isBattlecry)
                _lastAddsCards = false;
            // Consecutive Macaws repeat the same Battlecry. Shudderwock
            // is intentionally not assumed to guarantee a full enemy hand.
        }

        internal static int AvailableMana(int resources, int used, int temporary)
        {
            // RESOURCES_USED already includes locked Overload crystals.
            return Math.Max(0, resources + temporary - used);
        }

        internal static int NextTurnMana(int resources, int maxMana, int overloadOwed)
        {
            // Current-turn spent mana and temporary mana do not carry forward.
            // Gain one crystal up to the player's actual cap, then apply
            // any pending Overload for the upcoming turn.
            int cap = maxMana > 0 ? maxMana : 10;
            return Math.Max(0, Math.Min(cap, Math.Max(0, resources) + 1)
                - Math.Max(0, overloadOwed));
        }

        internal bool Evaluate(IEnumerable<KeyValuePair<string, int>> heldCards,
            int handCount, int maxHandSize, int availableMana,
            bool hasBoardSpace, bool opponentHasDeck)
        {
            if (!hasBoardSpace || !opponentHasDeck ||
                maxHandSize <= 0 || handCount < 0)
                return false;
            int free = maxHandSize - handCount;
            if (free != 1 && free != 2)
                return false;

            return heldCards.Any(card => card.Value >= 0 && card.Value <= availableMana &&
                (IsHandFiller(card.Key) || (BaseId(card.Key) == Macaw && _lastAddsCards)));
        }
    }
}
