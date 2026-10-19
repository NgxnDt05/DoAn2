using System;

namespace TourManagerPro.Models
{
    public class KpiCardModel
    {
        public string Title { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string GrowthRate { get; set; } = string.Empty;
        public string IconGeometryKey { get; set; } = string.Empty;
        public string AccentColorHex { get; set; } = "#10B981";

        public KpiCardModel() { }

        public KpiCardModel(string title, string value, string subtitle, string growthRate, string iconGeometryKey, string accentColorHex)
        {
            Title = title;
            Value = value;
            Subtitle = subtitle;
            GrowthRate = growthRate;
            IconGeometryKey = iconGeometryKey;
            AccentColorHex = accentColorHex;
        }
    }
}
