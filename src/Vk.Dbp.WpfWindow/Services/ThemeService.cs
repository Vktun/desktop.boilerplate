using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using Dabp.Services.Settings;
using Dabp.Utils.Exceptions;

namespace Dabp.WpfWindow.Services
{
    public interface IThemeService
    {
        string CurrentTheme { get; }

        void SetTheme(string themeName);

        string[] GetAvailableThemes();

        event EventHandler<ThemeChangedEventArgs> ThemeChanged;
    }

    public sealed class ThemeChangedEventArgs : EventArgs
    {
        public string OldTheme { get; set; } = string.Empty;

        public string NewTheme { get; set; } = string.Empty;
    }

    public sealed class ThemeService : IThemeService
    {
        private const string LightTheme = "Light";
        private const string DarkTheme = "Dark";
        private const string ThemeKey = "AppTheme";

        private readonly IAppSettingsService _appSettingsService;
        private string _currentTheme;

        public ThemeService(IAppSettingsService appSettingsService)
        {
            _appSettingsService = appSettingsService ?? throw new ArgumentNullException(nameof(appSettingsService));
            _currentTheme = NormalizeTheme(GetSavedTheme()) ?? LightTheme;

            ApplyThemeResourceDictionary(_currentTheme);
            Debug.WriteLine($"[ThemeService] Initialized theme: {_currentTheme}");
        }

        public string CurrentTheme => _currentTheme;

        public event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

        public void SetTheme(string themeName)
        {
            var normalized = NormalizeTheme(themeName);
            if (normalized is null || normalized == _currentTheme)
                return;

            var oldTheme = _currentTheme;
            // Load the resource dictionary before changing persisted/current state.
            ApplyThemeResourceDictionary(normalized);
            _currentTheme = normalized;
            SaveTheme(normalized);

            ThemeChanged?.Invoke(this, new ThemeChangedEventArgs
            {
                OldTheme = oldTheme,
                NewTheme = normalized
            });
        }

        private static string? NormalizeTheme(string? themeName)
        {
            if (string.Equals(themeName, LightTheme, StringComparison.OrdinalIgnoreCase)) return LightTheme;
            if (string.Equals(themeName, DarkTheme, StringComparison.OrdinalIgnoreCase)) return DarkTheme;
            return null;
        }

        public string[] GetAvailableThemes()
        {
            return new[] { LightTheme, DarkTheme };
        }

        private void ApplyThemeResourceDictionary(string themeName)
        {
            Application? app = Application.Current;
            if (app?.Resources is null)
            {
                return;
            }

            app.Dispatcher.VerifyAccess();
            var replacement = new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/Themes/{themeName}Theme.xaml", UriKind.Absolute)
            };
            var mergedDictionaries = app.Resources.MergedDictionaries;
            var themeIndexes = Enumerable.Range(0, mergedDictionaries.Count)
                .Where(index => IsLegacyTheme(mergedDictionaries[index])).ToArray();

            if (themeIndexes.Length == 0)
            {
                mergedDictionaries.Add(replacement);
                return;
            }

            // Replace the active dictionary at its existing precedence; no
            // intermediate empty theme and no global Antd style replacement.
            mergedDictionaries[themeIndexes[^1]] = replacement;
            for (int i = themeIndexes.Length - 2; i >= 0; i--)
                mergedDictionaries.RemoveAt(themeIndexes[i]);
        }

        private static bool IsLegacyTheme(ResourceDictionary dictionary)
        {
            var source = dictionary.Source?.ToString();
            return source is not null &&
                (source.EndsWith("/Themes/LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 source.EndsWith("/Themes/DarkTheme.xaml", StringComparison.OrdinalIgnoreCase));
        }

        private string? GetSavedTheme()
        {
            try
            {
                return _appSettingsService.GetValue<string?>(ThemeKey, null);
            }
            catch (Exception ex) when (ExpectedOperationExceptionFilter.IsExpectedFileOperationException(ex))
            {
                Debug.WriteLine($"[ThemeService] Failed to load theme: {ex.Message}");
                return null;
            }
        }

        private void SaveTheme(string themeName)
        {
            try
            {
                _appSettingsService.SetValue(ThemeKey, themeName);
            }
            catch (Exception ex) when (ExpectedOperationExceptionFilter.IsExpectedFileOperationException(ex))
            {
                Debug.WriteLine($"[ThemeService] Failed to save theme: {ex.Message}");
            }
        }
    }
}
