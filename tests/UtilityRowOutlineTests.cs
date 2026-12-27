using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HDT.Plugins.Graveyard;

public static class UtilityRowOutlineTests
{
    private static int _checks;
    private static void Check(bool pass, string message)
    {
        if (!pass) throw new Exception(message);
        _checks++;
    }

    private static void Layout(FrameworkElement row)
    {
        row.Measure(new Size(300, 34));
        row.Arrange(new Rect(0, 0, 300, 34));
        row.UpdateLayout();
    }

    public static int Run()
    {
        var row = new Grid { Width = 300, Height = 34 };
        var artwork = new Border { Background = Brushes.Blue };
        row.Children.Add(artwork);
        Layout(row);
        var size = row.DesiredSize;
        var outline = new UtilityRowOutline(row, row);
        Layout(row);
        Check(row.DesiredSize == size && outline.DesiredSize == new Size(0, 0), "Outline does not contribute to row sizing");
        Check(outline.RenderSize == new Size(300, 34), "Outline follows the existing row bounds");
        Check(row.Children.Count == 2 && Panel.GetZIndex(outline) == int.MaxValue, "Outline sits above the native row");
        Check(!outline.IsHitTestVisible && !outline.Focusable, "Outline does not capture input");

        var image = new RenderTargetBitmap(300, 34, 96, 96, PixelFormats.Pbgra32);
        image.Render(row);
        var pixel = new byte[4];
        image.CopyPixels(new Int32Rect(1, 17, 1, 1), pixel, 4, 0);
        Check(pixel[0] == 107 && pixel[1] == 213 && pixel[2] == 255 && pixel[3] == 255, "Rendered border matches Audio Amplifier utility gold");
        image.CopyPixels(new Int32Rect(150, 17, 1, 1), pixel, 4, 0);
        Check(pixel[0] == 255 && pixel[1] == 0 && pixel[2] == 0 && pixel[3] == 255, "Row artwork is unchanged inside the border");

        outline.Dispose();
        Check(row.Children.Count == 1 && ReferenceEquals(row.Children[0], artwork), "Disposal removes only the outline");
        outline.Dispose();
        Check(row.Children.Count == 1, "Repeated disposal is harmless");
        outline = new UtilityRowOutline(row, row);
        row.DataContext = new object();
        Check(outline.IsDisposed && row.Children.Count == 1, "Recycled row removes its old utility outline");
        outline = new UtilityRowOutline(row, row);
        row.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        Check(outline.IsDisposed && row.Children.Count == 1, "Unloaded row releases the outline");
        return _checks;
    }
}
