using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace HDT.Plugins.Graveyard
{
    internal sealed class UtilityRowOutline : FrameworkElement, IDisposable
    {
        private readonly FrameworkElement _owner;
        private readonly Panel _parent;
        private static readonly Pen GoldPen = MakePen();
        internal bool IsDisposed { get; private set; }

        internal UtilityRowOutline(FrameworkElement owner, Panel parent)
        {
            _owner = owner;
            _parent = parent;
            IsHitTestVisible = false;
            Focusable = false;
            ClipToBounds = true;
            HorizontalAlignment = HorizontalAlignment.Stretch;
            VerticalAlignment = VerticalAlignment.Stretch;
            Panel.SetZIndex(this, int.MaxValue);
            parent.Children.Add(this);
            owner.Unloaded += OnUnloaded;
            owner.DataContextChanged += OnDataContextChanged;
        }

        private static Pen MakePen()
        {
            // Same utility gold and thickness as Audio Amplifier's row outline.
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(255, 213, 107)), 2.5);
            pen.Freeze();
            return pen;
        }

        protected override void OnRender(DrawingContext context)
        {
            base.OnRender(context);
            if (RenderSize.Width <= GoldPen.Thickness || RenderSize.Height <= GoldPen.Thickness) return;
            var bounds = new Rect(RenderSize);
            bounds.Inflate(-GoldPen.Thickness / 2, -GoldPen.Thickness / 2);
            context.DrawRectangle(null, GoldPen, bounds);
        }

        private void OnUnloaded(object sender, RoutedEventArgs args) { Dispose(); }
        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs args) { Dispose(); }

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            _owner.Unloaded -= OnUnloaded;
            _owner.DataContextChanged -= OnDataContextChanged;
            _parent.Children.Remove(this);
        }
    }
}
