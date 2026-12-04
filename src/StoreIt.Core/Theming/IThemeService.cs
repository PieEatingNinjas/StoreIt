namespace StoreIt.Core.Theming;

public enum ThemeOption
{
    System,
    Light,
    Dark
}

public interface IThemeService
{
    ThemeOption GetCurrentTheme();
    void SetTheme(ThemeOption theme);
    void InitializeTheme();
}

public class ThemeChangedMessage
{
    public ThemeOption Theme { get; }

    public ThemeChangedMessage(ThemeOption theme)
    {
        Theme = theme;
    }
}