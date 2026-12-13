using System.Windows;
using Vktun.Antd;
using Vktun.Antd.Wpf;

namespace Vk.Dbp.WorkshopModule.Preview;

/// <summary>
/// Applies Antd tokens only to an opted-in view. The dynamic mode marker is
/// supplied by the existing host theme dictionaries; no application-wide overrides.
/// </summary>
public static class AntdPreviewScope
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(AntdPreviewScope), new PropertyMetadata(false, OnEnabledChanged));

    public static void SetEnabled(DependencyObject element, bool value) => element.SetValue(EnabledProperty, value);
    public static bool GetEnabled(DependencyObject element) => (bool)element.GetValue(EnabledProperty);

    public static readonly DependencyProperty ModeProperty = DependencyProperty.RegisterAttached(
        "Mode", typeof(string), typeof(AntdPreviewScope), new PropertyMetadata("Light", OnModeChanged));

    public static void SetMode(DependencyObject element, string value) => element.SetValue(ModeProperty, value);
    public static string GetMode(DependencyObject element) => (string?)element.GetValue(ModeProperty) ?? "Light";

    private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement view) return;
        view.Loaded -= OnLoaded;
        if (e.NewValue is true)
        {
            view.Loaded += OnLoaded;
            if (view.IsLoaded) Apply(view);
        }
    }

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement view && GetEnabled(view) && view.IsLoaded)
            Apply(view);
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement view) Apply(view);
    }

    private static void Apply(FrameworkElement view)
    {
        var resources = view.Resources.MergedDictionaries.OfType<AntdThemeResources>().FirstOrDefault();
        if (resources is null) return; // This scope never modifies Application.Resources.
        var profile = string.Equals(GetMode(view), "Dark", StringComparison.OrdinalIgnoreCase)
            ? AntdDesktopThemes.IndustrialDark : AntdDesktopThemes.Enterprise;
        var configuration = profile.Resolve();
        resources.ApplyTheme(configuration.Mode, configuration.Seed);
    }
}
