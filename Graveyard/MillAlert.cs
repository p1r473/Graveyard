using HearthDb.Enums;
using Hearthstone_Deck_Tracker.Hearthstone;
using Hearthstone_Deck_Tracker.Utility.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Core = Hearthstone_Deck_Tracker.API.Core;

namespace HDT.Plugins.Graveyard
{
    internal sealed class MillAlert : IDisposable
    {
        private readonly MillOpportunity _opportunity = new MillOpportunity(CardEffectCatalog.Describe);
        private Border _outline;
        private Canvas _counter;
        private bool _loggedError;

        internal bool RecordPlay(Card card)
        {
            if (card != null && !Core.Game.IsInMenu && BattlecryDetection.HasBattlecry(card))
                _opportunity.RecordPlay(CardEffectCatalog.DescribePlayed(card));
            return false;
        }

        internal void Reset()
        {
            _opportunity.Reset();
            Hide();
        }

        private void Hide()
        {
            if (_outline != null)
                _outline.Visibility = Visibility.Collapsed;
        }

        private bool Bind()
        {
            // Attach to HDT's real hand counter; follow its scale and layout.
            var label = Core.OverlayWindow.FindName("LblOpponentCardCount") as FrameworkElement;
            _counter = label?.Parent as Canvas;
            if (_counter == null)
                return false;

            _outline = new Border
            {
                IsHitTestVisible = false,
                BorderBrush = Brushes.Red,
                BorderThickness = new Thickness(3),
                Visibility = Visibility.Collapsed,
            };
            Canvas.SetLeft(_outline, 1);
            Canvas.SetTop(_outline, 1);
            Panel.SetZIndex(_outline, 100);
            _counter.Children.Add(_outline);
            return true;
        }

        internal void Update()
        {
            try
            {
                var game = Core.Game;
                var player = game.PlayerEntity;
                if (game.IsInMenu || game.IsBattlegroundsMatch || game.IsMercenariesMatch ||
                    !game.IsMulliganDone || player == null)
                {
                    Hide();
                    return;
                }

                bool ownTurn = player.HasTag(GameTag.CURRENT_PLAYER);
                int mana = ownTurn
                    ? MillOpportunity.AvailableMana(player.GetTag(GameTag.RESOURCES),
                        player.GetTag(GameTag.RESOURCES_USED), player.GetTag(GameTag.TEMP_RESOURCES))
                    : MillOpportunity.NextTurnMana(player.GetTag(GameTag.RESOURCES),
                        game.Player.MaxMana, player.GetTag(GameTag.OVERLOAD_OWED));

                // Use the entity's current COST tag, including zero-cost
                // discounts. Static card costs are only a fallback. During the
                // enemy turn, do not let turn-dependent CANT_PLAY suppress the preview.
                var held = game.Player.Hand
                    .Where(e => e.HasCardId && (!ownTurn || !e.HasTag(GameTag.CANT_PLAY)))
                    .Where(e => !ownTurn || !CardEffectCatalog.Describe(e.CardId).OutcastOnlyYou
                        || (e.GetTag(GameTag.ZONE_POSITION) != 1
                            && e.GetTag(GameTag.ZONE_POSITION) != game.Player.Hand.Count()))
                    .Select(e => new KeyValuePair<string, int>(e.CardId,
                        e.Tags.ContainsKey(GameTag.COST) ? e.GetTag(GameTag.COST) : e.Card.Cost));

                int maxHandSize = game.Opponent.MaxHandSize;
                if (maxHandSize <= 0)
                    maxHandSize = 10;
                bool show = _opportunity.Evaluate(held, game.Opponent.HandCount, maxHandSize,
                    mana, game.PlayerBoardCount < 7, game.Opponent.DeckCount, game.Player.DeckCount);

                if (!show || (_outline == null && !Bind()))
                {
                    Hide();
                    return;
                }

                // The hand count occupies the left half of CanvasOpponentCount.
                // Draw only a red outline, without changing the native text.
                double width = _counter.ActualWidth;
                double height = _counter.ActualHeight;
                if (!_counter.IsVisible || width < 4 || height < 4)
                {
                    Hide();
                    return;
                }
                _outline.Width = width / 2 - 2;
                _outline.Height = height - 2;
                _outline.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                Hide();
                if (!_loggedError)
                {
                    _loggedError = true;
                    Log.Error(ex);
                }
            }
        }

        public void Dispose()
        {
            if (_counter != null && _outline != null)
                _counter.Children.Remove(_outline);
            _outline = null;
            _counter = null;
        }
    }
}

