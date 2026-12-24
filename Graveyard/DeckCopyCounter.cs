using Hearthstone_Deck_Tracker;
using Hearthstone_Deck_Tracker.Controls;
using Hearthstone_Deck_Tracker.Hearthstone;
using Hearthstone_Deck_Tracker.Utility.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using Card = Hearthstone_Deck_Tracker.Hearthstone.Card;
using Core = Hearthstone_Deck_Tracker.API.Core;

namespace HDT.Plugins.Graveyard
{
    internal sealed class DeckCopyCounter : IDisposable
    {
        private static readonly MethodInfo GetDeckState = typeof(Player).GetMethod("GetDeckState", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly Dictionary<CardTile, NativeDeckCountSlot> _slots = new Dictionary<CardTile, NativeDeckCountSlot>();
        private DateTime _nextCount;
        private Dictionary<string, int> _remaining = new Dictionary<string, int>();
        private bool _loggedError;

        internal void Reset()
        {
            ClearSlots();
            _nextCount = DateTime.MinValue;
        }

        private static IEnumerable<CardTile> FindTiles(DependencyObject node)
        {
            var tile = node as CardTile;
            if (tile != null) { yield return tile; yield break; }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                foreach (var child in FindTiles(VisualTreeHelper.GetChild(node, i))) yield return child;
        }

        private Dictionary<string, int> ReadRemaining()
        {
            IEnumerable<Card> cards;
            if (DeckList.Instance.ActiveDeckVersion == null)
                cards = Core.Game.Player.KnownCardsInDeck;
            else
            {
                if (GetDeckState == null) throw new MissingMethodException("HDT Player.GetDeckState");
                var state = GetDeckState.Invoke(Core.Game.Player, null);
                var property = state?.GetType().GetProperty("RemainingInDeck");
                if (property == null) throw new MissingMemberException("HDT DeckState.RemainingInDeck");
                cards = property.GetValue(state) as IEnumerable<Card>;
                if (cards == null) throw new InvalidOperationException("HDT remaining deck cards unavailable");
            }
            return DeckCopyCount.RemainingByCardId(cards.Select(card => new KeyValuePair<string, int>(card.Id, card.Count)));
        }

        internal void Update()
        {
            try
            {
                var game = Core.Game;
                if (game.IsInMenu || !game.IsMulliganDone || game.IsBattlegroundsMatch || game.IsMercenariesMatch)
                {
                    Reset();
                    return;
                }
                if (DateTime.UtcNow >= _nextCount)
                {
                    _remaining = ReadRemaining();
                    _nextCount = DateTime.UtcNow.AddMilliseconds(500);
                }
                var list = Core.OverlayWindow.FindName("ListViewPlayer") as FrameworkElement;
                var active = new HashSet<CardTile>();
                if (list != null && list.IsVisible)
                {
                    foreach (var tile in FindTiles(list))
                    {
                        var model = tile.DataContext as CardTileViewModel;
                        var card = model?.Card;
                        // Pre-rendered themes bake icons into a bitmap. Do not partially change them.
                        if (!tile.IsVisible || model == null || model.IsPreRendered || card == null
                            || !card.IsCreated) continue;
                        int remaining;
                        _remaining.TryGetValue(CardEffectRules.BaseId(card.Id), out remaining);
                        NativeDeckCountSlot slot;
                        if (_slots.TryGetValue(tile, out slot) && slot.IsDisposed)
                        {
                            _slots.Remove(tile);
                            slot = null;
                        }
                        if (slot == null)
                        {
                            bool legendary = card.Rarity == HearthDb.Enums.Rarity.LEGENDARY
                                || (card.Rarity == HearthDb.Enums.Rarity.INVALID && card.GetTag(HearthDb.Enums.GameTag.ELITE) > 0);
                            slot = NativeDeckCountSlot.TryCreate(tile, remaining, legendary);
                            if (slot == null) continue;
                            _slots[tile] = slot;
                            Log.Info("Graveyard HDT deck count active: card=" + card.Id + ", remaining=" + remaining);
                        }
                        slot.SetRemaining(remaining);
                        active.Add(tile);
                    }
                }
                foreach (var tile in _slots.Keys.Where(tile => !active.Contains(tile)).ToList())
                {
                    _slots[tile].Dispose();
                    _slots.Remove(tile);
                }

            }
            catch (Exception ex)
            {
                ClearSlots();
                if (!_loggedError) { _loggedError = true; Log.Error(ex); }
            }
        }

        private void ClearSlots()
        {
            foreach (var slot in _slots.Values) slot.Dispose();
            _slots.Clear();
        }

        public void Dispose() { ClearSlots(); }
    }
}
