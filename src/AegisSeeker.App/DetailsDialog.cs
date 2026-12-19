using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.Brush;
using WpfButton = System.Windows.Controls.Button;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;

namespace AegisSeeker.App;

internal static class DetailsDialog
{
    public static void Show(Window owner, string title, string details)
    {
        var resources = WpfApplication.Current.Resources;
        var dialog = new Window
        {
            Owner = owner,
            Title = title,
            Width = 500,
            MinWidth = 420,
            MaxWidth = 600,
            SizeToContent = SizeToContent.Height,
            MaxHeight = 620,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.CanResize,
            ShowInTaskbar = false,
            Background = (WpfBrush)resources["AegisBackgroundBrush"],
            Foreground = (WpfBrush)resources["AegisTextPrimaryBrush"],
            FontFamily = owner.FontFamily,
            FontSize = owner.FontSize
        };

        var closeButton = new WpfButton
        {
            Content = "Close",
            MinWidth = 92,
            IsDefault = true,
            IsCancel = true,
            HorizontalAlignment = WpfHorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
            Padding = new Thickness(14, 8, 14, 8)
        };
        closeButton.Click += (_, _) => dialog.Close();

        var content = new StackPanel { Margin = new Thickness(22) };
        content.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = (WpfBrush)resources["AegisTextPrimaryBrush"],
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new ScrollViewer
        {
            MaxHeight = 420,
            Margin = new Thickness(0, 12, 0, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock
            {
                Text = details,
                TextWrapping = TextWrapping.Wrap,
                Foreground = (WpfBrush)resources["AegisTextSecondaryBrush"]
            }
        });
        content.Children.Add(closeButton);
        dialog.Content = new Border
        {
            Background = (WpfBrush)resources["AegisSurfaceBrush"],
            BorderBrush = (WpfBrush)resources["AegisBorderBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = content
        };
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                dialog.Close();
                args.Handled = true;
            }
        };
        dialog.ContentRendered += (_, _) => closeButton.Focus();
        dialog.ShowDialog();
    }
}
