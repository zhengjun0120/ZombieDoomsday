// @trace FR-13-01 FR-13-02 SYS-14 (UI system)
namespace ZombieDoomsday.UI
{
    using UnityEngine;

    /// <summary>
    /// Shared runtime font provider for the UI system. The built-in LegacyRuntime font has no
    /// CJK glyphs, so UI text that contains Chinese asks for an OS dynamic font (Microsoft
    /// YaHei / SimHei on Windows, PingFang SC on macOS, Noto/WenQuanYi on Linux) and falls
    /// back to LegacyRuntime only when no OS font can be created.
    /// </summary>
    public static class UiFonts
    {
        private static readonly string[] PreferredFonts =
        {
            "Microsoft YaHei",
            "Microsoft YaHei UI",
            "SimHei",
            "PingFang SC",
            "Hiragino Sans GB",
            "Noto Sans CJK SC",
            "Source Han Sans SC",
            "WenQuanYi Micro Hei",
            "Arial Unicode MS",
            "Arial"
        };

        private static Font cached;

        public static Font Get()
        {
            if (cached != null)
            {
                return cached;
            }

            cached = Font.CreateDynamicFontFromOSFont(PreferredFonts, 32);
            if (cached == null)
            {
                cached = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return cached;
        }
    }
}
