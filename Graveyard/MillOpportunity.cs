using System;
using System.Collections.Generic;
using System.Linq;

namespace HDT.Plugins.Graveyard
{
    internal sealed class MillOpportunity
    {
        private readonly Func<string, CardEffectProfile> _resolve;
        private readonly List<CardEffectProfile> _battlecries = new List<CardEffectProfile>();
        private CardEffectProfile _last = new CardEffectProfile();

        internal MillOpportunity(Func<string, CardEffectProfile> resolve)
        {
            _resolve = resolve;
        }

        internal void Reset()
        {
            _battlecries.Clear();
            _last = new CardEffectProfile();
        }

        internal void RecordPlay(string cardId, bool isBattlecry)
        {
            if (isBattlecry) RecordPlay(_resolve(cardId));
        }

        internal void RecordPlay(CardEffectProfile effect)
        {
            if (effect.RepeatLast || effect.RepeatAll)
            {
                _last = CardEffectProfile.Combine((effect.RepeatAll ? (IEnumerable<CardEffectProfile>)_battlecries : new[] { _last })
                    .Concat(new[] { effect }));
                if (effect.Gifts > 0 || effect.Draws > 0 || effect.OwnDeckGifts > 0 || effect.DrawUntil > 0)
                    _battlecries.Add(CardEffectProfile.Combine(new[] { effect }));
            }
            else
            {
                _last = effect;
                _battlecries.Add(effect);
            }
        }

        internal static int AvailableMana(int resources, int used, int temporary)
        {
            // RESOURCES_USED already includes locked Overload crystals.
            return Math.Max(0, resources + temporary - used);
        }

        internal static int NextTurnMana(int resources, int maxMana, int overloadOwed)
        {
            int cap = maxMana > 0 ? maxMana : 10;
            return Math.Max(0, Math.Min(cap, Math.Max(0, resources) + 1)
                - Math.Max(0, overloadOwed));
        }

        internal bool Evaluate(IEnumerable<KeyValuePair<string, int>> heldCards,
            int handCount, int maxHandSize, int availableMana,
            bool hasBoardSpace, bool opponentHasDeck)
        {
            return Evaluate(heldCards, handCount, maxHandSize, availableMana,
                hasBoardSpace, opponentHasDeck ? int.MaxValue : 0, int.MaxValue);
        }

        internal bool Evaluate(IEnumerable<KeyValuePair<string, int>> heldCards,
            int handCount, int maxHandSize, int availableMana,
            bool hasBoardSpace, int opponentDeckCount, int ownDeckCount)
        {
            if (opponentDeckCount <= 0 || maxHandSize <= 0 || handCount < 0) return false;
            int free = maxHandSize - handCount;
            if (free <= 0) return false;
            return heldCards.Any(card =>
            {
                if (card.Value < 0 || card.Value > availableMana) return false;
                var held = _resolve(card.Key);
                if (held.RequiresBoardSpace && !hasBoardSpace) return false;
                var effect = held.RepeatAll ? CardEffectProfile.Combine(_battlecries.Concat(new[] { held }))
                    : held.RepeatLast ? CardEffectProfile.Combine(new[] { _last, held }) : held;
                return effect.PotentialGain(handCount, opponentDeckCount, ownDeckCount) >= free;
            });
        }
    }
}
