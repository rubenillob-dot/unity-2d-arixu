using UnityEngine;

namespace Arixu.UI
{
    /// <summary>
    /// Paleta de colores unificada inspirada en el logo oficial de ImArixu + Simba
    /// y la estética arcade nocturna de la comunidad.
    /// Todos los paneles, botones, barras y destacados reutilizan estos tokens HEX.
    /// </summary>
    public static class ArixuThemeColors
    {
        // Tokens HEX exactos (documentados para referencia rápida)
        public const string HexBgCarbonIndigo = "#0B0E1D";
        public const string HexSubPanelIndigo = "#131833";
        public const string HexTopHudGlass = "#090C1A";
        public const string HexNeonCyan = "#00E5FF";
        public const string HexElectricMagenta = "#FF2E93";
        public const string HexNeonPurple = "#8B2CF5";
        public const string HexArcadeGold = "#FFD60A";
        public const string HexViceGreen = "#16E58C";
        public const string HexDangerCrimson = "#FF3355";
        public const string HexTextPrimary = "#F8FAFF";
        public const string HexTextSecondary = "#B8C7E8";

        public static readonly Color PanelBase = WithAlpha(FromHex(HexBgCarbonIndigo), 0.94f);
        public static readonly Color SubPanel = WithAlpha(FromHex(HexSubPanelIndigo), 0.92f);
        public static readonly Color TopHudGlass = WithAlpha(FromHex(HexTopHudGlass), 0.86f);
        public static readonly Color NeonCyan = FromHex(HexNeonCyan);
        public static readonly Color ElectricMagenta = FromHex(HexElectricMagenta);
        public static readonly Color NeonPurple = FromHex(HexNeonPurple);
        public static readonly Color ArcadeGold = FromHex(HexArcadeGold);
        public static readonly Color ViceGreen = FromHex(HexViceGreen);
        public static readonly Color DangerCrimson = FromHex(HexDangerCrimson);
        public static readonly Color TextPrimary = FromHex(HexTextPrimary);
        public static readonly Color TextSecondary = FromHex(HexTextSecondary);
        public static readonly Color ButtonNeutral = WithAlpha(FromHex("#1D254A"), 0.96f);

        private static Color FromHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }
    }
}
