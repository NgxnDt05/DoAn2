using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace TourManagerPro.Services
{
    /// <summary>
    /// Quản lý chế độ hiển thị Sáng (Light) / Tối (Dark) toàn cục bằng DynamicResource
    /// và tự động lưu lựa chọn vào %LocalAppData%\TourManagerPro\theme.txt.
    /// </summary>
    public static class ThemeManager
    {
        private static readonly string PreferencePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TourManagerPro",
            "theme.txt");

        public static bool IsDarkMode { get; private set; } = false;

        public static event Action<bool>? ThemeChanged;

        private static readonly Dictionary<string, string> LightPalette = new()
        {
            ["WorkspaceBackgroundBrush"]     = "#F8FAFC",
            ["HeaderBackgroundBrush"]        = "#FFFFFF",
            ["CardBackgroundBrush"]          = "#FFFFFF",
            ["CardBorderBrush"]              = "#E2E8F0",
            ["SurfaceSubtleBrush"]           = "#F8FAFC",
            ["SurfaceHoverBrush"]            = "#F1F5F9",
            ["InputBackgroundBrush"]         = "#FFFFFF",
            ["InputBorderBrush"]             = "#CBD5E1",
            ["InputReadOnlyBackgroundBrush"] = "#EEF2F7",
            ["InputReadOnlyBorderBrush"]     = "#CBD5E1",
            ["InputReadOnlyTextBrush"]       = "#334155",
            ["InputDisabledBackgroundBrush"] = "#E2E8F0",
            ["InputDisabledBorderBrush"]     = "#CBD5E1",
            ["InputDisabledTextBrush"]       = "#64748B",

            ["DataGridBgBrush"]              = "#FFFFFF",
            ["DataGridAltRowBrush"]          = "#F8FAFC",
            ["DataGridRowBorderBrush"]       = "#F1F5F9",
            ["DataGridGridLineBrush"]        = "#E2E8F0",
            ["DataGridRowHoverBrush"]        = "#F1F5F9",
            ["DataGridRowSelectedBrush"]     = "#EFF6FF",
            ["DataGridRowSelectedTextBrush"] = "#0F172A",

            ["TabTrackBgBrush"]              = "#E2E8F0",
            ["TabTrackBorderBrush"]          = "#CBD5E1",
            ["TabActiveBgBrush"]             = "#FFFFFF",
            ["TabActiveBorderBrush"]         = "#CBD5E1",
            ["TabActiveTextBrush"]           = "#0F172A",
            ["ProgressTrackBgBrush"]         = "#E2E8F0",
            ["ScrollTrackBgBrush"]           = "#F1F5F9",
            ["ScrollThumbBgBrush"]           = "#CBD5E1",

            ["BadgeSuccessBgBrush"]          = "#ECFDF5",
            ["BadgeSuccessBorderBrush"]      = "#A7F3D0",
            ["BadgeSuccessTextBrush"]        = "#065F46",
            ["BadgeInfoBgBrush"]             = "#E0F2FE",
            ["BadgeInfoBorderBrush"]         = "#7DD3FC",
            ["BadgeInfoTextBrush"]           = "#0369A1",
            ["BadgeWarnBgBrush"]             = "#FFFBEB",
            ["BadgeWarnBorderBrush"]         = "#FCD34D",
            ["BadgeWarnTextBrush"]           = "#92400E",
            ["BadgeDangerBgBrush"]           = "#FEF2F2",
            ["BadgeDangerBorderBrush"]       = "#FCA5A5",
            ["BadgeDangerTextBrush"]         = "#991B1B",
            ["BadgePurpleBgBrush"]           = "#EDE9FE",
            ["BadgePurpleTextBrush"]         = "#6D28D9",
            ["AccentLinkTextBrush"]          = "#0369A1",

            ["TextPrimaryBrush"]             = "#0F172A",
            ["TextSecondaryBrush"]           = "#64748B",
            ["TextMutedBrush"]               = "#94A3B8"
        };

        private static readonly Dictionary<string, string> DarkPalette = new()
        {
            ["WorkspaceBackgroundBrush"]     = "#0B1120",
            ["HeaderBackgroundBrush"]        = "#111827",
            ["CardBackgroundBrush"]          = "#1E293B",
            ["CardBorderBrush"]              = "#334155",
            ["SurfaceSubtleBrush"]           = "#172033",
            ["SurfaceHoverBrush"]            = "#253348",
            ["InputBackgroundBrush"]         = "#0F172A",
            ["InputBorderBrush"]             = "#475569",
            ["InputReadOnlyBackgroundBrush"] = "#162235",
            ["InputReadOnlyBorderBrush"]     = "#334A66",
            ["InputReadOnlyTextBrush"]       = "#D6E2F0",
            ["InputDisabledBackgroundBrush"] = "#131C2B",
            ["InputDisabledBorderBrush"]     = "#2A3A52",
            ["InputDisabledTextBrush"]       = "#8698B0",

            ["DataGridBgBrush"]              = "#1E293B",
            ["DataGridAltRowBrush"]          = "#172033",
            ["DataGridRowBorderBrush"]       = "#283548",
            ["DataGridGridLineBrush"]        = "#2D3B50",
            ["DataGridRowHoverBrush"]        = "#283548",
            ["DataGridRowSelectedBrush"]     = "#1E3A5F",
            ["DataGridRowSelectedTextBrush"] = "#F8FAFC",

            ["TabTrackBgBrush"]              = "#0F172A",
            ["TabTrackBorderBrush"]          = "#334155",
            ["TabActiveBgBrush"]             = "#253449",
            ["TabActiveBorderBrush"]         = "#3B5270",
            ["TabActiveTextBrush"]           = "#F8FAFC",
            ["ProgressTrackBgBrush"]         = "#334155",
            ["ScrollTrackBgBrush"]           = "#0F172A",
            ["ScrollThumbBgBrush"]           = "#475569",

            ["BadgeSuccessBgBrush"]          = "#0E2E26",
            ["BadgeSuccessBorderBrush"]      = "#15654D",
            ["BadgeSuccessTextBrush"]        = "#6EE7B7",
            ["BadgeInfoBgBrush"]             = "#102A43",
            ["BadgeInfoBorderBrush"]         = "#1D5682",
            ["BadgeInfoTextBrush"]           = "#7DD3FC",
            ["BadgeWarnBgBrush"]             = "#2D220D",
            ["BadgeWarnBorderBrush"]         = "#7A5218",
            ["BadgeWarnTextBrush"]           = "#FCD34D",
            ["BadgeDangerBgBrush"]           = "#33161D",
            ["BadgeDangerBorderBrush"]       = "#802A36",
            ["BadgeDangerTextBrush"]         = "#FCA5A5",
            ["BadgePurpleBgBrush"]           = "#241A42",
            ["BadgePurpleTextBrush"]         = "#C4B5FD",
            ["AccentLinkTextBrush"]          = "#38BDF8",

            ["TextPrimaryBrush"]             = "#F1F5F9",
            ["TextSecondaryBrush"]           = "#94A3B8",
            ["TextMutedBrush"]               = "#76879F"
        };

        public static void LoadSavedTheme()
        {
            bool dark = false;
            try
            {
                if (File.Exists(PreferencePath))
                {
                    string saved = File.ReadAllText(PreferencePath).Trim();
                    dark = string.Equals(saved, "Dark", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                dark = false;
            }

            ApplyTheme(dark, savePreference: false);
        }

        public static void ApplyTheme(bool isDark, bool savePreference = true)
        {
            IsDarkMode = isDark;
            var palette = isDark ? DarkPalette : LightPalette;

            var appResources = Application.Current?.Resources;
            if (appResources != null)
            {
                foreach (var kv in palette)
                {
                    var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value));
                    brush.Freeze();
                    appResources[kv.Key] = brush;
                }
            }

            if (savePreference)
            {
                SavePreference(isDark);
            }

            ThemeChanged?.Invoke(isDark);
        }

        private static void SavePreference(bool isDark)
        {
            try
            {
                string? dir = Path.GetDirectoryName(PreferencePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(PreferencePath, isDark ? "Dark" : "Light");
            }
            catch
            {
                // Bỏ qua lỗi ghi file cấu hình cục bộ để không gián đoạn trải nghiệm
            }
        }
    }
}
