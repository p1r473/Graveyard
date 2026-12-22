using Hearthstone_Deck_Tracker;
using Hearthstone_Deck_Tracker.Hearthstone;
using Hearthstone_Deck_Tracker.Utility.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Card = Hearthstone_Deck_Tracker.Hearthstone.Card;
using Core = Hearthstone_Deck_Tracker.API.Core;

namespace HDT.Plugins.Graveyard
{
    internal sealed class ShudderwockDeckCounter : FrameworkElement, IDisposable
    {
        private static readonly MethodInfo GetDeckState = typeof(Player).GetMethod("GetDeckState", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly Dictionary<Type, PropertyInfo> _cardProperties = new Dictionary<Type, PropertyInfo>();
        private readonly Typeface _font = new Typeface(new FontFamily("Arial"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        private readonly Pen _textOutline = new Pen(Brushes.Black, 1.3);
        private List<Rect> _markers = new List<Rect>();
        private Panel _canvas;
        private DateTime _nextCount;
        private int _remaining;
        private int _lastLoggedCount = -1;
        private bool _loggedError;

        internal ShudderwockDeckCounter()
        {
            IsHitTestVisible = false;
            Focusable = false;
            ClipToBounds = true;
            Visibility = Visibility.Collapsed;
            _textOutline.Freeze();
        }

        internal void Reset()
        {
            _nextCount = DateTime.MinValue;
            _lastLoggedCount = -1;
            _markers.Clear();
            Visibility = Visibility.Collapsed;
        }

        private static ItemsControl FindItems(DependencyObject node)
        {
            var items = node as ItemsControl;
            if (items != null) return items;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                var found = FindItems(VisualTreeHelper.GetChild(node, i));
                if (found != null) return found;
            }
            return null;
        }

        private static FrameworkElement FindGift(DependencyObject node)
        {
            var element = node as FrameworkElement;
            if (element != null && element.IsVisible)
            {
                var binding = BindingOperations.GetBinding(element, VisibilityProperty);
                if (element.Name == "IconCreated" || binding?.Path?.Path == "IsCreatedIconVisible") return element;
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                var found = FindGift(VisualTreeHelper.GetChild(node, i));
                if (found != null) return found;
            }
            return null;
        }

        private int ReadRemaining()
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
            return ShudderwockDeckCount.Remaining(cards.Select(card => new KeyValuePair<string, int>(card.Id, card.Count)));
        }

        internal void Update()
        {
            try
            {
                var game = Core.Game;
                if (game.IsInMenu || !game.IsMulliganDone || game.IsBattlegroundsMatch || game.IsMercenariesMatch)
                {
                    Visibility = Visibility.Collapsed;
                    _nextCount = DateTime.MinValue;
                    return;
                }
                var canvas = Core.OverlayCanvas;
                if (_canvas != canvas)
                {
                    Dispose();
                    _canvas = canvas;
                    _canvas.Children.Add(this);
                    Panel.SetZIndex(this, 110);
                }
                if (Width != canvas.ActualWidth) Width = canvas.ActualWidth;
                if (Height != canvas.ActualHeight) Height = canvas.ActualHeight;
                bool changed = false;
                if (DateTime.UtcNow >= _nextCount)
                {
                    int remaining = ReadRemaining();
                    changed = remaining != _remaining;
                    _remaining = remaining;
                    _nextCount = DateTime.UtcNow.AddMilliseconds(500);
                }
                var list = Core.OverlayWindow.FindName("ListViewPlayer") as FrameworkElement;
                var items = list != null ? FindItems(list) : null;
                var next = new List<Rect>();
                if (items != null && list.IsVisible)
                {
                    var listBounds = list.TransformToVisual(this).TransformBounds(new Rect(list.RenderSize));
                    foreach (var item in items.Items)
                    {
                        if (item == null) continue;
                        PropertyInfo property;
                        if (!_cardProperties.TryGetValue(item.GetType(), out property))
                        {
                            property = item.GetType().GetProperty("Card");
                            _cardProperties[item.GetType()] = property;
                        }
                        var card = property?.GetValue(item) as Card;
                        if (card == null || !card.IsCreated || !ShudderwockDeckCount.IsShudderwock(card.Id)) continue;
                        var container = items.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement;
                        var gift = container != null ? FindGift(container) : null;
                        if (gift == null || gift.ActualWidth < 2 || gift.ActualHeight < 2) continue;
                        Rect bounds;
                        try { bounds = gift.TransformToVisual(this).TransformBounds(new Rect(gift.RenderSize)); }
                        catch (InvalidOperationException) { continue; }
                        if (listBounds.Contains(bounds)) next.Add(bounds);
                    }
                }
                changed |= next.Count != _markers.Count;
                for (int i = 0; !changed && i < next.Count; i++) changed = next[i] != _markers[i];
                _markers = next;
                Visibility = next.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (changed) InvalidateVisual();
            }
            catch (Exception ex)
            {
                Visibility = Visibility.Collapsed;
                if (!_loggedError) { _loggedError = true; Log.Error(ex); }
            }
        }

        protected override void OnRender(DrawingContext context)
        {
            base.OnRender(context);
            foreach (var marker in _markers)
            {
                var text = new FormattedText(_remaining.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, _font, Math.Max(10, Math.Min(16, marker.Height)), Brushes.White,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                var position = new Point(marker.X + (marker.Width - text.Width) / 2, marker.Y + (marker.Height - text.Height) / 2);
                context.DrawGeometry(Brushes.White, _textOutline, text.BuildGeometry(position));
            }
            if (_lastLoggedCount != _remaining && _markers.Count > 0)
            {
                _lastLoggedCount = _remaining;
                Log.Info("Graveyard Shudderwock gift count active: " + _remaining);
            }
        }

        public void Dispose()
        {
            _canvas?.Children.Remove(this);
            _canvas = null;
            _markers.Clear();
        }
    }
}
