namespace Acestrap.Enums
{
    /// <summary>
    /// Capture-based realtime post-process modes (SkSL / multi-pass).
    /// These produce glossy/refraction-style looks without injecting into Roblox.
    /// </summary>
    public enum RealtimeShaderMode
    {
        [EnumName(StaticName = "Off")]
        Off,

        [EnumName(StaticName = "Glossy Refraction")]
        GlossyRefraction,

        [EnumName(StaticName = "Crystal Glass")]
        CrystalGlass,

        [EnumName(StaticName = "Wet Rainy")]
        WetRainy,

        [EnumName(StaticName = "Chrome Bloom")]
        ChromeBloom,

        [EnumName(StaticName = "Cinematic SSR-ish")]
        CinematicSsr
    }
}
