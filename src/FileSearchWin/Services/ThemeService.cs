using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace FileSearchWin.Services;

public static partial class ThemeService
{
    private const int DwmaUseImmersiveDarkMode = 20;
    private const int DwmaUseImmersiveDarkModeBefore20H1 = 19;

    public static void ApplyAppTheme(System.Windows.Application application)
    {
        var isDarkMode = IsDarkModeEnabled();
        var palette = isDarkMode ? ThemePalette.Dark : ThemePalette.Light;

        SetBrush(application, "WindowBackgroundBrush", palette.WindowBackground);
        SetBrush(application, "SurfaceBrush", palette.Surface);
        SetBrush(application, "SurfaceAltBrush", palette.SurfaceAlt);
        SetBrush(application, "ControlBackgroundBrush", palette.ControlBackground);
        SetBrush(application, "ControlBorderBrush", palette.ControlBorder);
        SetBrush(application, "SectionBorderBrush", palette.SectionBorder);
        SetBrush(application, "TextBrush", palette.Text);
        SetBrush(application, "SecondaryTextBrush", palette.SecondaryText);
        SetBrush(application, "AccentBrush", palette.Accent);
        SetBrush(application, "AccentTextBrush", palette.AccentText);
        SetBrush(application, "SelectionBrush", palette.Selection);
        SetBrush(application, "SelectionTextBrush", palette.SelectionText);
        SetBrush(application, "HoverBrush", palette.Hover);
        SetBrush(application, "PressedBrush", palette.Pressed);
        SetBrush(application, "DisabledBackgroundBrush", palette.DisabledBackground);
        SetBrush(application, "DisabledBorderBrush", palette.DisabledBorder);
        SetBrush(application, "DisabledTextBrush", palette.DisabledText);
        SetBrush(application, "ScrollBarBackgroundBrush", palette.ScrollBarBackground);
        SetBrush(application, "ScrollThumbBrush", palette.ScrollThumb);
        SetBrush(application, "ScrollThumbHoverBrush", palette.ScrollThumbHover);
    }

    public static void ApplyWindowTheme(System.Windows.Window window)
    {
        var windowHandle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
        if (windowHandle == IntPtr.Zero)
        {
            return;
        }

        var useDarkMode = IsDarkModeEnabled() ? 1 : 0;
        DwmSetWindowAttribute(windowHandle, DwmaUseImmersiveDarkMode, ref useDarkMode, sizeof(int));
        DwmSetWindowAttribute(windowHandle, DwmaUseImmersiveDarkModeBefore20H1, ref useDarkMode, sizeof(int));
    }

    private static bool IsDarkModeEnabled()
    {
        const string personalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(personalizeKeyPath);
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int appMode && appMode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static void SetBrush(System.Windows.Application application, string key, System.Windows.Media.Color color)
    {
        var brush = new System.Windows.Media.SolidColorBrush(color);
        brush.Freeze();
        application.Resources[key] = brush;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);

    private sealed record ThemePalette(
        System.Windows.Media.Color WindowBackground,
        System.Windows.Media.Color Surface,
        System.Windows.Media.Color SurfaceAlt,
        System.Windows.Media.Color ControlBackground,
        System.Windows.Media.Color ControlBorder,
        System.Windows.Media.Color SectionBorder,
        System.Windows.Media.Color Text,
        System.Windows.Media.Color SecondaryText,
        System.Windows.Media.Color Accent,
        System.Windows.Media.Color AccentText,
        System.Windows.Media.Color Selection,
        System.Windows.Media.Color SelectionText,
        System.Windows.Media.Color Hover,
        System.Windows.Media.Color Pressed,
        System.Windows.Media.Color DisabledBackground,
        System.Windows.Media.Color DisabledBorder,
        System.Windows.Media.Color DisabledText,
        System.Windows.Media.Color ScrollBarBackground,
        System.Windows.Media.Color ScrollThumb,
        System.Windows.Media.Color ScrollThumbHover)
    {
        public static ThemePalette Light { get; } = new(
            WindowBackground: System.Windows.Media.Color.FromRgb(246, 248, 251),
            Surface: System.Windows.Media.Colors.White,
            SurfaceAlt: System.Windows.Media.Color.FromRgb(246, 248, 251),
            ControlBackground: System.Windows.Media.Colors.White,
            ControlBorder: System.Windows.Media.Color.FromRgb(217, 225, 234),
            SectionBorder: System.Windows.Media.Color.FromRgb(217, 225, 234),
            Text: System.Windows.Media.Color.FromRgb(22, 27, 34),
            SecondaryText: System.Windows.Media.Color.FromRgb(88, 101, 116),
            Accent: System.Windows.Media.Color.FromRgb(0, 120, 212),
            AccentText: System.Windows.Media.Colors.White,
            Selection: System.Windows.Media.Color.FromRgb(220, 236, 252),
            SelectionText: System.Windows.Media.Color.FromRgb(22, 27, 34),
            Hover: System.Windows.Media.Color.FromRgb(237, 244, 252),
            Pressed: System.Windows.Media.Color.FromRgb(215, 233, 250),
            DisabledBackground: System.Windows.Media.Color.FromRgb(240, 243, 246),
            DisabledBorder: System.Windows.Media.Color.FromRgb(214, 221, 229),
            DisabledText: System.Windows.Media.Color.FromRgb(138, 151, 165),
            ScrollBarBackground: System.Windows.Media.Color.FromRgb(229, 235, 241),
            ScrollThumb: System.Windows.Media.Color.FromRgb(152, 166, 183),
            ScrollThumbHover: System.Windows.Media.Color.FromRgb(122, 138, 157));

        public static ThemePalette Dark { get; } = new(
            WindowBackground: System.Windows.Media.Color.FromRgb(30, 32, 36),
            Surface: System.Windows.Media.Color.FromRgb(37, 40, 46),
            SurfaceAlt: System.Windows.Media.Color.FromRgb(44, 48, 54),
            ControlBackground: System.Windows.Media.Color.FromRgb(44, 48, 54),
            ControlBorder: System.Windows.Media.Color.FromRgb(64, 69, 77),
            SectionBorder: System.Windows.Media.Color.FromRgb(52, 57, 65),
            Text: System.Windows.Media.Color.FromRgb(238, 241, 245),
            SecondaryText: System.Windows.Media.Color.FromRgb(184, 191, 199),
            Accent: System.Windows.Media.Color.FromRgb(86, 156, 214),
            AccentText: System.Windows.Media.Colors.White,
            Selection: System.Windows.Media.Color.FromRgb(63, 74, 89),
            SelectionText: System.Windows.Media.Color.FromRgb(238, 241, 245),
            Hover: System.Windows.Media.Color.FromRgb(54, 59, 67),
            Pressed: System.Windows.Media.Color.FromRgb(67, 75, 86),
            DisabledBackground: System.Windows.Media.Color.FromRgb(49, 53, 60),
            DisabledBorder: System.Windows.Media.Color.FromRgb(66, 71, 80),
            DisabledText: System.Windows.Media.Color.FromRgb(129, 136, 145),
            ScrollBarBackground: System.Windows.Media.Color.FromRgb(46, 50, 57),
            ScrollThumb: System.Windows.Media.Color.FromRgb(112, 121, 134),
            ScrollThumbHover: System.Windows.Media.Color.FromRgb(142, 152, 166));
    }
}
