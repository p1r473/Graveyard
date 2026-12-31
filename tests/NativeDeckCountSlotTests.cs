using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Hearthstone_Deck_Tracker;
using HDT.Plugins.Graveyard;

public class CountSlotTestModel
{
    public bool IsCountVisible { get; set; }
    public bool IsCreatedIconVisible { get { return true; } }
    public int Count { get { return 1; } }
    public Visibility LocalVisibility { get { return Visibility.Visible; } }
}

public static class NativeDeckCountSlotTests
{
    private static string _libraries;
    private static int _checks;
    private static readonly ImageSource Star = new DrawingImage(new GeometryDrawing(Brushes.Gold, null, Geometry.Parse("M 5,0 L 6,3 L 10,4 L 7,6 L 8,10 L 5,8 L 2,10 L 3,6 L 0,4 L 4,3 Z")));
    private sealed class Fixture
    {
        internal Grid Row = new Grid();
        internal Control Count = new Control { Width = 23, Height = 34 };
        internal Control Gift = new Control { Width = 23, Height = 34 };
        internal Control Decoy = new Control();
        internal ControlTemplate Original = Template();
        internal Fixture(bool visible)
        {
            Row.DataContext = new CountSlotTestModel { IsCountVisible = visible };
            Count.Style = Style("IsCountVisible", Original);
            Gift.Style = Style("IsCreatedIconVisible", Template());
            var decoyStyle = new Style(typeof(Control));
            var trigger = new DataTrigger { Binding = new Binding("IsCountVisible"), Value = true };
            trigger.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(1)));
            decoyStyle.Triggers.Add(trigger);
            Decoy.Style = decoyStyle;
            Row.Children.Add(Decoy);
            Row.Children.Add(Count);
            Row.Children.Add(Gift);
            Layout(Row);
        }
    }

    private static ControlTemplate Template()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, Brushes.DarkSlateGray);
        var grid = new FrameworkElementFactory(typeof(Grid));
        var text = new FrameworkElementFactory(typeof(OutlinedTextBlock));
        text.SetValue(OutlinedTextBlock.FontFamilyProperty, new FontFamily("Arial"));
        text.SetValue(OutlinedTextBlock.FontSizeProperty, 17.0);
        text.SetValue(OutlinedTextBlock.FillProperty, Brushes.Gold);
        text.SetBinding(OutlinedTextBlock.TextProperty, new Binding("Count"));
        grid.AppendChild(text);
        var star = new FrameworkElementFactory(typeof(Image));
        star.SetValue(Image.SourceProperty, Star);
        grid.AppendChild(star);
        border.AppendChild(grid);
        return new ControlTemplate(typeof(Control)) { VisualTree = border };
    }

    private static Style Style(string role, ControlTemplate template)
    {
        var result = new Style(typeof(Control));
        result.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed));
        var trigger = new DataTrigger { Binding = new Binding(role), Value = true };
        trigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible));
        trigger.Setters.Add(new Setter(Control.TemplateProperty, template));
        result.Triggers.Add(trigger);
        return result;
    }

    private static void Layout(FrameworkElement element)
    {
        element.Measure(new Size(300, 34));
        element.Arrange(new Rect(0, 0, 300, 34));
        element.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.DataBind, new Action(delegate { }));
    }

    private static T Find<T>(DependencyObject node) where T : DependencyObject
    {
        var found = node as T;
        if (found != null) return found;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            found = Find<T>(VisualTreeHelper.GetChild(node, i));
            if (found != null) return found;
        }
        return null;
    }

    private static void Check(bool pass, string message)
    {
        if (!pass) throw new Exception(message);
        _checks++;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run()
    {
        var fixture = new Fixture(true);
        var giftTemplate = fixture.Gift.Template;
        var slot = NativeDeckCountSlot.TryCreate(fixture.Row, 3);
        Check(slot != null, "Count control recognized through native style trigger");
        Layout(fixture.Row);
        Check(fixture.Count.Template != fixture.Original, "Native count template replaced");
        Check(fixture.Decoy.ReadLocalValue(Control.TemplateProperty) == DependencyProperty.UnsetValue, "Margin-only trigger is not a count slot");
        Check(Find<Image>(fixture.Count) == null, "Legendary star image removed from count template");
        Check(Find<OutlinedTextBlock>(fixture.Count).Text == "3", "Remaining deck count rendered");
        Check(ReferenceEquals(Find<Border>(fixture.Count).Background, Brushes.DarkSlateGray), "Native count background preserved");
        Check(Find<OutlinedTextBlock>(fixture.Count).FontSize == 17, "Native count font size preserved");
        Check(fixture.Count.Width == 23, "Native count slot width preserved");
        Check(fixture.Gift.Visibility == Visibility.Collapsed && fixture.Gift.Template == giftTemplate, "Created-card gift replaced by numeric count");
        foreach (int count in new[] { 1, 2, 12, 0 })
        {
            slot.SetRemaining(count);
            Layout(fixture.Row);
            Check((count == 0 ? slot.CountText == string.Empty && fixture.Count.Visibility == Visibility.Collapsed : Find<OutlinedTextBlock>(fixture.Count).Text == count.ToString()), "Count update " + count);
            Check(Find<Image>(fixture.Count) == null, "Star stays absent at count " + count);
        }
        Check(((CountSlotTestModel)fixture.Row.DataContext).Count == 1, "Native card model is not modified");
        slot.Dispose();
        Layout(fixture.Row);
        Check(fixture.Count.ReadLocalValue(Control.TemplateProperty) == DependencyProperty.UnsetValue, "Local template override cleared");
        Check(fixture.Count.ReadLocalValue(UIElement.VisibilityProperty) == DependencyProperty.UnsetValue, "Local visibility override cleared");
        Check(fixture.Count.Template == fixture.Original && Find<Image>(fixture.Count) != null, "Original native template restored");
        Check(fixture.Gift.Template == giftTemplate && fixture.Gift.Visibility == Visibility.Visible, "Created-card marker restored after disposal");

        fixture = new Fixture(false);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 0);
        Layout(fixture.Row);
        Check(fixture.Count.Visibility == Visibility.Collapsed && slot.CountText == string.Empty, "Hand-only created card has no zero badge");
        slot.SetRemaining(3);
        Layout(fixture.Row);
        Check(fixture.Count.Visibility == Visibility.Visible && Find<OutlinedTextBlock>(fixture.Count).Text == "3", "Shuffled-in copies make the numeric badge visible");
        var fallbackText = Find<OutlinedTextBlock>(fixture.Count);
        Check(fallbackText.FontFamily.Source.Contains("#Chunkfive"), "Initially hidden count slot uses HDT's number font");
        GlyphTypeface resolvedFont;
        Check(new Typeface(fallbackText.FontFamily, fallbackText.FontStyle, fallbackText.FontWeight, fallbackText.FontStretch).TryGetGlyphTypeface(out resolvedFont)
            && resolvedFont.FontUri.AbsoluteUri.IndexOf("HearthstoneDeckTracker;component/resources/chunkfive.otf", StringComparison.OrdinalIgnoreCase) >= 0,
            "Fallback resolves to the embedded HDT font instead of a system substitute");
        Check(fallbackText.FontSize == 17 && fallbackText.FontWeight == FontWeights.Normal && fallbackText.FontStretch == FontStretches.Condensed,
            "Fallback keeps native HDT numeric size and styling");
        slot.SetRemaining(0);
        Layout(fixture.Row);
        Check(fixture.Count.Visibility == Visibility.Collapsed && fixture.Gift.Visibility == Visibility.Collapsed, "Drawing the last copy hides both zero badge and gift");
        slot.Dispose();
        Check(fixture.Count.Visibility == Visibility.Collapsed, "Originally collapsed style restored");
        Check(fixture.Count.ReadLocalValue(UIElement.VisibilityProperty) == DependencyProperty.UnsetValue, "Hidden zero badge restores the native visibility binding");

        fixture = new Fixture(true);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 2);
        fixture.Row.DataContext = new CountSlotTestModel { IsCountVisible = true };
        Check(slot.IsDisposed && fixture.Count.ReadLocalValue(Control.TemplateProperty) == DependencyProperty.UnsetValue, "Recycled row restores its native template");

        fixture = new Fixture(true);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 2);
        fixture.Row.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        Check(slot.IsDisposed, "Unloaded row releases the override");

        fixture = new Fixture(true);
        fixture.Count.Template = Template();
        var custom = fixture.Count.Template;
        Check(NativeDeckCountSlot.TryCreate(fixture.Row, 2) == null && fixture.Count.Template == custom, "Existing local template override respected");

        fixture = new Fixture(true);
        fixture.Count.SetBinding(UIElement.VisibilityProperty, new Binding("LocalVisibility"));
        var binding = BindingOperations.GetBindingBase(fixture.Count, UIElement.VisibilityProperty);
        Check(NativeDeckCountSlot.TryCreate(fixture.Row, 2) == null && ReferenceEquals(binding, BindingOperations.GetBindingBase(fixture.Count, UIElement.VisibilityProperty)), "Existing visibility binding respected");

        fixture = new Fixture(true);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 2);
        custom = Template();
        fixture.Count.Template = custom;
        slot.Dispose();
        Check(fixture.Count.Template == custom, "Later external template override preserved");

        fixture = new Fixture(true);
        fixture.Count.Style = new Style(typeof(Control), fixture.Count.Style);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 2);
        Check(slot != null, "Inherited style trigger recognized");
        slot.Dispose();
        Check(NativeDeckCountSlot.TryCreate(new Grid(), 2) == null, "Unrecognized row left unchanged");

        fixture = new Fixture(true);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 12, true);
        Layout(fixture.Row);
        var icon = Find<Image>(fixture.Count);
        var number = Find<OutlinedTextBlock>(fixture.Count);
        Check(icon != null && ReferenceEquals(icon.Source, Star), "Native legendary star retained");
        Check(number.Text == "12", "Legendary card has the actual count");
        var iconBounds = icon.TransformToAncestor(fixture.Count).TransformBounds(new Rect(icon.RenderSize));
        var textBounds = number.TransformToAncestor(fixture.Count).TransformBounds(new Rect(number.RenderSize));
        Check(iconBounds.Right < textBounds.Left, "Legendary star and number are side by side without overlap");
        Check(icon.ActualWidth == 14 && icon.ActualHeight == 14, "Legendary star is readable instead of a seven-pixel dot");
        Check(fixture.Count.Width == 23 && fixture.Count.ActualWidth >= 44 && fixture.Row.ActualWidth == 300 && fixture.Gift.Visibility == Visibility.Collapsed, "Legendary treatment reuses gift space without widening the row");
        slot.SetRemaining(1);
        Layout(fixture.Row);
        Check(Find<Image>(fixture.Count) != null && Find<OutlinedTextBlock>(fixture.Count).Text == "1", "Single copy keeps star and number visible");
        var countBounds = fixture.Count.TransformToAncestor(fixture.Row).TransformBounds(new Rect(fixture.Count.RenderSize));
        var rendered = new RenderTargetBitmap(300, 34, 96, 96, PixelFormats.Pbgra32);
        rendered.Render(fixture.Row);
        var pixel = new byte[4];
        rendered.CopyPixels(new Int32Rect((int)countBounds.Right - 4, (int)countBounds.Top + 3, 1, 1), pixel, 4, 0);
        Check(pixel[0] == 79 && pixel[1] == 79 && pixel[2] == 47, "Old top-right yellow speck is absent");
        foreach (int copies in new[] { 0, 2, 5, 12 })
        {
            slot.SetRemaining(copies);
            Layout(fixture.Row);
            icon = Find<Image>(fixture.Count);
            number = Find<OutlinedTextBlock>(fixture.Count);
            iconBounds = icon.TransformToAncestor(fixture.Count).TransformBounds(new Rect(icon.RenderSize));
            textBounds = number.TransformToAncestor(fixture.Count).TransformBounds(new Rect(number.RenderSize));
            Check(number.Text == (copies > 0 ? copies.ToString() : string.Empty) && iconBounds.Right < textBounds.Left, "Star remains separate at count " + copies);
        }
        slot.Dispose();
        Check(fixture.Gift.Visibility == Visibility.Visible, "Legendary row restores created marker");
        Check(fixture.Count.ReadLocalValue(FrameworkElement.MinWidthProperty) == DependencyProperty.UnsetValue && fixture.Count.ActualWidth <= 44, "Original minimum width restored");

        fixture = new Fixture(true);
        fixture.Count.SetBinding(FrameworkElement.WidthProperty, new Binding("Width") { Source = new Border { Width = 23 } });
        var widthBinding = BindingOperations.GetBindingBase(fixture.Count, FrameworkElement.WidthProperty);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 5, true);
        Check(slot != null && ReferenceEquals(widthBinding, BindingOperations.GetBindingBase(fixture.Count, FrameworkElement.WidthProperty)), "Native width binding retained");
        slot.Dispose();
        Check(ReferenceEquals(widthBinding, BindingOperations.GetBindingBase(fixture.Count, FrameworkElement.WidthProperty)), "Native width binding unchanged after disposal");

        fixture = new Fixture(true);
        fixture.Count.MinWidth = 32;
        Check(NativeDeckCountSlot.TryCreate(fixture.Row, 5, true) == null && fixture.Count.MinWidth == 32, "Existing local minimum width respected");

        fixture = new Fixture(true);
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 2);
        fixture.Count.Visibility = Visibility.Hidden;
        slot.SetRemaining(0);
        Check(fixture.Count.Visibility == Visibility.Hidden, "Count updates preserve a later local visibility override");
        slot.Dispose();
        Check(fixture.Count.Visibility == Visibility.Hidden, "Disposal preserves a later local visibility override");

        fixture = new Fixture(true);
        Find<OutlinedTextBlock>(fixture.Count).FontFamily = fallbackText.FontFamily;
        slot = NativeDeckCountSlot.TryCreate(fixture.Row, 12, true);
        Layout(fixture.Row);
        icon = Find<Image>(fixture.Count);
        number = Find<OutlinedTextBlock>(fixture.Count);
        iconBounds = icon.TransformToAncestor(fixture.Count).TransformBounds(new Rect(icon.RenderSize));
        textBounds = number.TransformToAncestor(fixture.Count).TransformBounds(new Rect(number.RenderSize));
        Check(number.FontFamily.Source.Contains("#Chunkfive") && iconBounds.Right < textBounds.Left,
            "Real HDT font keeps a two-digit count separate from the legendary star");
        Check(textBounds.Right <= fixture.Count.RenderSize.Width && textBounds.Left >= 0,
            "Real HDT digits fit within the existing row's count space");
        slot.Dispose();
    }

    [STAThread]
    public static int Main(string[] args)
    {
        _libraries = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs request)
        {
            string name = new AssemblyName(request.Name).Name;
            string file = Path.Combine(_libraries, name + (name == "HearthstoneDeckTracker" ? ".exe" : ".dll"));
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        try { if (Application.Current == null) new Application(); Run(); Console.WriteLine("Passed " + _checks + " native count-slot tests"); Console.WriteLine("Passed " + UtilityRowOutlineTests.Run() + " utility outline tests"); Console.WriteLine("Passed " + LegendaryIconRefreshTests.Run() + " legendary refresh tests"); return 0; }
        catch (Exception error) { Console.WriteLine(error); return 1; }
    }
}
