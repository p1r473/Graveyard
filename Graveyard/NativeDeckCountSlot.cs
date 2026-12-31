using Hearthstone_Deck_Tracker;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace HDT.Plugins.Graveyard
{
    internal sealed class NativeDeckCountSlot : INotifyPropertyChanged, IDisposable
    {
        private readonly FrameworkElement _row;
        private readonly Control _count;
        private readonly Control _gift;
        private readonly ControlTemplate _template;
        private readonly bool _expandedLegendary;
        private const double LegendarySlotMinimum = 44.0;
        private int _remaining;
        private Visibility _countVisibility;
        internal bool IsDisposed { get; private set; }
        public string CountText { get { return _remaining > 0 ? _remaining.ToString(CultureInfo.InvariantCulture) : string.Empty; } }
        public event PropertyChangedEventHandler PropertyChanged;

        private NativeDeckCountSlot(FrameworkElement row, Control count, Control gift, int remaining, ImageSource star)
        {
            _row = row;
            _count = count;
            _gift = gift;
            _remaining = remaining;
            _expandedLegendary = star != null;
            _template = MakeTemplate(count, star);
            if (_expandedLegendary) count.MinWidth = LegendarySlotMinimum;
            count.Template = _template;
            _countVisibility = remaining > 0 || _expandedLegendary ? Visibility.Visible : Visibility.Collapsed;
            count.Visibility = _countVisibility;
            gift.Visibility = Visibility.Collapsed;
            row.Unloaded += OnUnloaded;
            row.DataContextChanged += OnDataContextChanged;
        }

        internal static NativeDeckCountSlot TryCreate(FrameworkElement row, int remaining, bool legendary = false)
        {
            var count = FindControl(row, "IsCountVisible");
            var gift = FindControl(row, "IsCreatedIconVisible");
            if (count == null || gift == null) return null;
            // Preserve any pre-existing local overrides or bindings.
            if (count.ReadLocalValue(Control.TemplateProperty) != DependencyProperty.UnsetValue
                || count.ReadLocalValue(UIElement.VisibilityProperty) != DependencyProperty.UnsetValue
                || gift.ReadLocalValue(UIElement.VisibilityProperty) != DependencyProperty.UnsetValue
                || (legendary && count.ReadLocalValue(FrameworkElement.MinWidthProperty) != DependencyProperty.UnsetValue)) return null;
            count.ApplyTemplate();
            var nativeStar = FindVisual<Image>(count);
            var star = legendary ? (nativeStar != null ? nativeStar.Source : null)
                ?? count.TryFindResource("LegendaryStar") as ImageSource : null;
            if (legendary && star == null) return null;
            return new NativeDeckCountSlot(row, count, gift, remaining, star);
        }

        private static Control FindControl(DependencyObject node, string role)
        {
            var control = node as Control;
            if (control != null)
            {
                for (var style = control.Style; style != null; style = style.BasedOn)
                {
                    foreach (var trigger in style.Triggers.OfType<DataTrigger>())
                    {
                        var binding = trigger.Binding as Binding;
                        if (binding != null && binding.Path != null && binding.Path.Path == role
                            && trigger.Setters.OfType<Setter>().Any(setter => setter.Property == Control.TemplateProperty))
                            return control;
                    }
                }
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                var found = FindControl(VisualTreeHelper.GetChild(node, i), role);
                if (found != null) return found;
            }
            return null;
        }

        private static T FindVisual<T>(DependencyObject node) where T : DependencyObject
        {
            var result = node as T;
            if (result != null) return result;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                result = FindVisual<T>(VisualTreeHelper.GetChild(node, i));
                if (result != null) return result;
            }
            return null;
        }

        private ControlTemplate MakeTemplate(Control control, ImageSource star)
        {
            control.ApplyTemplate();
            var nativeText = FindVisual<OutlinedTextBlock>(control);
            var nativeBorder = FindVisual<Border>(control);
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, nativeBorder != null ? nativeBorder.Background : Brushes.Transparent);
            border.SetValue(Border.BorderBrushProperty, nativeBorder != null ? nativeBorder.BorderBrush : Brushes.Black);
            border.SetValue(Border.BorderThicknessProperty, nativeBorder != null ? nativeBorder.BorderThickness : new Thickness(1, 0, 0, 0));
            var text = new FrameworkElementFactory(typeof(OutlinedTextBlock));
            text.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            text.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            text.SetValue(OutlinedTextBlock.FontSizeProperty, nativeText != null ? nativeText.FontSize : 17.0);
            text.SetValue(OutlinedTextBlock.FontFamilyProperty, nativeText != null ? nativeText.FontFamily : new FontFamily(new Uri("pack://application:,,,/HearthstoneDeckTracker;component/"), "./resources/#Chunkfive"));
            text.SetValue(OutlinedTextBlock.FontStretchProperty, nativeText != null ? nativeText.FontStretch : FontStretches.Condensed);
            text.SetValue(OutlinedTextBlock.FontWeightProperty, nativeText != null ? nativeText.FontWeight : FontWeights.Normal);
            text.SetValue(OutlinedTextBlock.FillProperty, nativeText != null ? nativeText.Fill : new SolidColorBrush(Color.FromRgb(240, 195, 72)));
            text.SetValue(OutlinedTextBlock.StrokeProperty, nativeText != null ? nativeText.Stroke : Brushes.Black);
            text.SetValue(OutlinedTextBlock.StrokeWidthProperty, nativeText != null ? nativeText.StrokeWidth : 2.0);
            text.SetValue(OutlinedTextBlock.TextWrappingProperty, TextWrapping.NoWrap);
            text.SetBinding(OutlinedTextBlock.TextProperty, new Binding("CountText") { Source = this });
            var contents = new FrameworkElementFactory(typeof(DockPanel));
            if (star != null)
            {
                text.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 2, 0));
                var icon = new FrameworkElementFactory(typeof(Image));
                icon.SetValue(Image.SourceProperty, star);
                icon.SetValue(FrameworkElement.WidthProperty, 14.0);
                icon.SetValue(FrameworkElement.HeightProperty, 14.0);
                icon.SetValue(DockPanel.DockProperty, Dock.Left);
                icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
                icon.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 3, 0));
                icon.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
                contents.AppendChild(icon);
            }
            contents.AppendChild(text);
            border.AppendChild(contents);
            return new ControlTemplate(typeof(Control)) { VisualTree = border };
        }

        internal void SetRemaining(int remaining)
        {
            if (IsDisposed || _remaining == remaining) return;
            _remaining = remaining;
            if (Equals(_count.ReadLocalValue(UIElement.VisibilityProperty), _countVisibility))
            {
                _countVisibility = remaining > 0 || _expandedLegendary ? Visibility.Visible : Visibility.Collapsed;
                _count.Visibility = _countVisibility;
            }
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs("CountText"));
        }

        private void OnUnloaded(object sender, RoutedEventArgs args) { Dispose(); }
        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs args) { Dispose(); }

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            _row.Unloaded -= OnUnloaded;
            _row.DataContextChanged -= OnDataContextChanged;
            if (ReferenceEquals(_count.ReadLocalValue(Control.TemplateProperty), _template))
                _count.ClearValue(Control.TemplateProperty);
            if (Equals(_count.ReadLocalValue(UIElement.VisibilityProperty), _countVisibility))
                _count.ClearValue(UIElement.VisibilityProperty);
            if (_expandedLegendary && Equals(_count.ReadLocalValue(FrameworkElement.MinWidthProperty), LegendarySlotMinimum))
                _count.ClearValue(FrameworkElement.MinWidthProperty);
            if (Equals(_gift.ReadLocalValue(UIElement.VisibilityProperty), Visibility.Collapsed))
                _gift.ClearValue(UIElement.VisibilityProperty);
        }
    }
}
