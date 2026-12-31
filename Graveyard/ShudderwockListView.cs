using Hearthstone_Deck_Tracker.Controls;
using Hearthstone_Deck_Tracker.Utility.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Card = Hearthstone_Deck_Tracker.Hearthstone.Card;

namespace HDT.Plugins.Graveyard
{
    internal sealed class ShudderwockListView : NormalView
    {
        private readonly Dictionary<string, bool> _highlighted = new Dictionary<string, bool>();
        private readonly RowOutlines _outlines;

        internal ShudderwockListView()
        {
            SortByCostDescending = true;
            Children.Remove(View);
            var layer = new Grid();
            layer.Children.Add(View);
            _outlines = new RowOutlines(View, card =>
            {
                bool utility;
                return card != null && _highlighted.TryGetValue(card.Name, out utility)
                    ? (utility ? 2 : 1) : 0;
            });
            layer.Children.Add(_outlines);
            Children.Add(layer);
        }

        public override bool Update(Card card)
        {
            var displayCard = ZilliaxDisplayCost.Resolve(card);
            if (!base.Update(displayCard)) return false;
            if (displayCard != card)
            {
                var match = Cards.FirstOrDefault(c => c.Name == card.Name);
                if (match != null && match.Cost != displayCard.Cost)
                {
                    match.Cost = displayCard.Cost;
                    View.Update(Cards.OrderByDescending(c => c.Cost).ToList(), false);
                }
            }
            if (CardEffectCatalog.IsUtility(card.Id)) _highlighted[card.Name] = true;
            else if (CardEffectCatalog.DescribePlayed(card).Combo != ComboPart.None)
                _highlighted[card.Name] = false;
            _outlines.Refresh();
            return true;
        }

        private sealed class RowOutlines : FrameworkElement
        {
            private struct Row
            {
                internal Rect Bounds;
                internal int Kind;
            }
            private readonly AnimatedCardList _list;
            private readonly Func<Card, int> _kind;
            private readonly Dictionary<Type, PropertyInfo> _cardProperties = new Dictionary<Type, PropertyInfo>();
            private readonly LegendaryIconRefresh _legendaryIcons = new LegendaryIconRefresh();
            private List<Row> _rows = new List<Row>();
            private bool _logged;
            private static readonly Pen ComboPen = MakePen(109, 243, 160);
            private static readonly Pen UtilityPen = MakePen(255, 213, 107);

            internal RowOutlines(AnimatedCardList list, Func<Card, int> kind)
            {
                _list = list;
                _kind = kind;
                IsHitTestVisible = false;
                Focusable = false;
                ClipToBounds = true;
                Loaded += (sender, args) => { _list.LayoutUpdated += LayoutChanged; Refresh(); };
                Unloaded += (sender, args) => { _list.LayoutUpdated -= LayoutChanged; _legendaryIcons.Clear(); };
            }

            private static Pen MakePen(byte r, byte g, byte b)
            {
                var pen = new Pen(new SolidColorBrush(Color.FromRgb(r, g, b)), 2.5);
                pen.Freeze();
                return pen;
            }

            private void LayoutChanged(object sender, EventArgs args) { Refresh(); }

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

            internal void Refresh()
            {
                if (!IsLoaded) return;
                _legendaryIcons.Refresh(_list);
                var next = new List<Row>();
                var items = FindItems(_list);
                if (items != null)
                {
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
                        int kind = _kind(card);
                        var container = items.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement;
                        if (kind == 0 || container == null || !container.IsVisible
                            || container.ActualWidth < 5 || container.ActualHeight < 5) continue;
                        Rect bounds;
                        try { bounds = container.TransformToVisual(this).TransformBounds(new Rect(container.RenderSize)); }
                        catch (InvalidOperationException) { continue; }
                        bounds.Inflate(-1.25, -1.25);
                        next.Add(new Row { Bounds = bounds, Kind = kind });
                    }
                }
                bool changed = next.Count != _rows.Count;
                for (int i = 0; !changed && i < next.Count; i++)
                    changed = next[i].Kind != _rows[i].Kind || next[i].Bounds != _rows[i].Bounds;
                if (!changed) return;
                _rows = next;
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext context)
            {
                base.OnRender(context);
                foreach (var row in _rows)
                    context.DrawRectangle(null, row.Kind == 2 ? UtilityPen : ComboPen, row.Bounds);
                if (!_logged && _rows.Count > 0)
                {
                    _logged = true;
                    Log.Info("Graveyard Shudderwock row outlines active");
                }
            }
        }
    }
}
