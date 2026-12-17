using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AegisSeeker.App;

public static class MotionEffects
{
    public static readonly DependencyProperty EnableHoverProperty = DependencyProperty.RegisterAttached(
        "EnableHover",
        typeof(bool),
        typeof(MotionEffects),
        new PropertyMetadata(false, OnEnableHoverChanged));

    public static void SetEnableHover(DependencyObject element, bool value) =>
        element.SetValue(EnableHoverProperty, value);

    public static bool GetEnableHover(DependencyObject element) =>
        (bool)element.GetValue(EnableHoverProperty);

    private static void OnEnableHoverChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs eventArgs)
    {
        if (dependencyObject is not FrameworkElement element)
        {
            return;
        }

        if ((bool)eventArgs.NewValue)
        {
            element.MouseEnter += OnMouseEnter;
            element.MouseLeave += OnMouseLeave;
        }
        else
        {
            element.MouseEnter -= OnMouseEnter;
            element.MouseLeave -= OnMouseLeave;
        }
    }

    private static void OnMouseEnter(object sender, System.Windows.Input.MouseEventArgs eventArgs) =>
        AnimateHover(sender, 1.015);

    private static void OnMouseLeave(object sender, System.Windows.Input.MouseEventArgs eventArgs) =>
        AnimateHover(sender, 1);

    private static void AnimateHover(object sender, double scale)
    {
        if (!SystemParameters.ClientAreaAnimation ||
            sender is not FrameworkElement { IsEnabled: true, RenderTransform: ScaleTransform transform })
        {
            return;
        }

        var animation = new DoubleAnimation(scale, TimeSpan.FromMilliseconds(100))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }
}
