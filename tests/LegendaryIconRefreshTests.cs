using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using HDT.Plugins.Graveyard;

public sealed class LegendaryRefreshModel : INotifyPropertyChanged
{
    private int _count = 1;
    public event PropertyChangedEventHandler PropertyChanged;
    public int Count
    {
        get { return _count; }
        set { _count = value; var handler = PropertyChanged; if (handler != null) handler(this, new PropertyChangedEventArgs("Count")); }
    }
    public bool IsLegendaryIconVisible { get { return Count == 1; } }
    public bool IsCreatedIconVisible { get { return true; } }
}

public static class LegendaryIconRefreshTests
{
    private static int _checks;
    private static void Check(bool pass, string message) { if (!pass) throw new Exception(message); _checks++; }
    private static void Flush() { Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.DataBind, new Action(delegate { })); }

    public static int Run()
    {
        var root = new Grid();
        var source = new LegendaryRefreshModel();
        var star = new Image { DataContext = source };
        star.SetBinding(UIElement.VisibilityProperty, new Binding("IsLegendaryIconVisible") { Converter = new BooleanToVisibilityConverter() });
        var gift = new Image { DataContext = source };
        gift.SetBinding(UIElement.VisibilityProperty, new Binding("IsCreatedIconVisible") { Converter = new BooleanToVisibilityConverter() });
        root.Children.Add(star);
        root.Children.Add(gift);
        var binding = BindingOperations.GetBindingBase(star, UIElement.VisibilityProperty);
        var refresh = new LegendaryIconRefresh();
        Flush();
        Check(star.Visibility == Visibility.Visible, "Single-copy native star starts visible");
        source.Count = 2;
        Flush();
        Check(star.Visibility == Visibility.Visible, "Reproduced HDT's missing derived-property notification");
        refresh.Refresh(root);
        Check(star.Visibility == Visibility.Collapsed, "Repeat count two clears the stale star");
        Check(source.Count == 2, "Battlecry repeat count is unchanged");
        Check(ReferenceEquals(binding, BindingOperations.GetBindingBase(star, UIElement.VisibilityProperty)), "Native star binding is preserved");
        Check(gift.Visibility == Visibility.Visible, "Unrelated created-marker binding is untouched");
        source.Count = 1;
        refresh.Refresh(root);
        Check(star.Visibility == Visibility.Visible, "Returning to one restores the native star");
        source.Count = 3;
        refresh.Refresh(root);
        Check(star.Visibility == Visibility.Collapsed, "Further repeat-count changes remain correct");
        star.Visibility = Visibility.Hidden;
        refresh.Refresh(root);
        Check(star.Visibility == Visibility.Hidden, "Explicit local visibility override is respected");
        root.Children.Remove(star);
        refresh.Refresh(root);
        refresh.Clear();
        Check(root.Children.Count == 1, "Detached markers are safely forgotten");
        return _checks;
    }
}
