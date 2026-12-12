using LHA.BlazorWasm.Services.Storage;

namespace LHA.BlazorWasm.Services.Theme;

internal sealed class ThemeService(ThemeState themeState, ILocalStorageService localStorage) : IThemeService
{
    private const string ThemeStorageKey = "app:theme";

    public CThemeMode CurrentTheme => themeState.CurrentTheme;

    public string ThemeClass => CurrentTheme switch
    {
        CThemeMode.Light => "theme-light",
        CThemeMode.Dark => "theme-dark",
        CThemeMode.System => "theme-dark",
        _ => "theme-dark"
    };

    public async Task InitializeAsync()
    {
        var savedThemeStr = await localStorage.GetAsync<string>(ThemeStorageKey);

        if (Enum.TryParse<CThemeMode>(savedThemeStr, out var savedTheme))
        {
            themeState.NotifyThemeChanged(savedTheme);
        }
        else
        {
            themeState.NotifyThemeChanged(CThemeMode.Dark);
        }
    }

    public async Task SetThemeAsync(CThemeMode theme)
    {
        if (themeState.CurrentTheme != theme)
        {
            await localStorage.SetAsync(ThemeStorageKey, theme.ToString());
            themeState.NotifyThemeChanged(theme);
        }
    }
}
