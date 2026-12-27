using Hearthstone_Deck_Tracker.Controls;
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
    internal sealed class OpponentUtilityHighlight : IDisposable
    {
        private readonly Dictionary<CardTile, UtilityRowOutline> _rows = new Dictionary<CardTile, UtilityRowOutline>();
        private bool _loggedError;

        private static IEnumerable<CardTile> FindTiles(DependencyObject node)
        {
            var tile = node as CardTile;
            if (tile != null) { yield return tile; yield break; }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                foreach (var child in FindTiles(VisualTreeHelper.GetChild(node, i))) yield return child;
        }

        internal void Update()
        {
            try
            {
                var game = Core.Game;
                if (game.IsInMenu || game.IsBattlegroundsMatch || game.IsMercenariesMatch)
                {
                    Reset();
                    return;
                }
                var list = Core.OverlayWindow.FindName("ListViewOpponent") as FrameworkElement;
                var active = new HashSet<CardTile>();
                if (list != null && list.IsVisible)
                {
                    foreach (var tile in FindTiles(list))
                    {
                        var model = tile.DataContext as CardTileViewModel;
                        if (!tile.IsVisible || model?.Card == null || !CardEffectCatalog.IsOpponentUtility(model.Card.Id)) continue;
                        var parent = ((ContentControl)tile).Content as Panel;
                        if (parent == null) continue;
                        UtilityRowOutline outline;
                        if (_rows.TryGetValue(tile, out outline) && outline.IsDisposed)
                        {
                            _rows.Remove(tile);
                            outline = null;
                        }
                        if (outline == null)
                        {
                            _rows[tile] = new UtilityRowOutline(tile, parent);
                            Log.Info("Graveyard opponent utility outline active: " + model.Card.Id);
                        }
                        active.Add(tile);
                    }
                }
                foreach (var tile in _rows.Keys.Where(tile => !active.Contains(tile)).ToList())
                {
                    _rows[tile].Dispose();
                    _rows.Remove(tile);
                }
            }
            catch (Exception ex)
            {
                Reset();
                if (!_loggedError) { _loggedError = true; Log.Error(ex); }
            }
        }

        internal void Reset()
        {
            foreach (var outline in _rows.Values) outline.Dispose();
            _rows.Clear();
        }

        public void Dispose() { Reset(); }
    }
}
