using System.Drawing;

namespace CleanKeys;

internal static class AppConstants
{
    public const string AppName = "CleanKeys";
    public const string AppSubtitle = "Temporarily disable your keyboard while cleaning.";
    public const string KeyboardEnabledStatus = "Keyboard is enabled";
    public const string CleaningModeHeading = "Cleaning Mode Active";
    public const string CleaningModeStatus = "Keyboard input is temporarily disabled";
    public const string EnableKeyboardNow = "Enable Keyboard Now";
    public const string SafetyNote =
        "Mouse remains active. Keyboard automatically re-enables when the timer ends.";
    public const string CleaningInstruction =
        "Use your mouse to re-enable the keyboard, or wait for the timer to finish.";
    public const string EmergencyInstruction =
        "Emergency unlock: hold left + right mouse buttons for 3 seconds.";
    public const string HookFailureMessage =
        "Keyboard blocking could not be started. Please restart the app and try again.";

    public static readonly TimeSpan ThirtySeconds = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan SixtySeconds = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan TwoMinutes = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan EmergencyHoldDuration = TimeSpan.FromSeconds(3);

    public static readonly Size NormalWindowSize = new(820, 610);
    public static readonly Size MinimumWindowSize = new(700, 540);

    public static readonly Color Background = Color.FromArgb(18, 20, 24);
    public static readonly Color Surface = Color.FromArgb(29, 32, 38);
    public static readonly Color SurfaceHover = Color.FromArgb(39, 43, 51);
    public static readonly Color TextPrimary = Color.FromArgb(246, 247, 249);
    public static readonly Color TextSecondary = Color.FromArgb(171, 178, 190);
    public static readonly Color Accent = Color.FromArgb(74, 124, 255);
    public static readonly Color AccentHover = Color.FromArgb(94, 141, 255);
    public static readonly Color Success = Color.FromArgb(57, 201, 131);
    public static readonly Color Warning = Color.FromArgb(255, 184, 77);
}
