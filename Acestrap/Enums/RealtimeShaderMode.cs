namespace Acestrap.Enums
{
    /// <summary>
    /// Capture-based realtime post-process modes (SkSL multi-pass).
    /// External to RobloxPlayerBeta — no DLL inject / Hyperion bypass.
    /// </summary>
    public enum RealtimeShaderMode
    {
        [EnumName(StaticName = "Off")]
        Off,

        [EnumName(StaticName = "Glossy Reflections")]
        GlossyRefraction,

        [EnumName(StaticName = "Crystal Glass")]
        CrystalGlass,

        [EnumName(StaticName = "Wet Rainy")]
        WetRainy,

        [EnumName(StaticName = "Chrome Bloom")]
        ChromeBloom,

        [EnumName(StaticName = "Cinematic SSR")]
        CinematicSsr,

        /// <summary>Multi-bounce screen-space reflections + soft contact shadows (RT-look, not hardware RT).</summary>
        [EnumName(StaticName = "Soft Ray-Trace Look")]
        SoftRaytrace,

        /// <summary>SSAO-style darkening + contact shadows + mild specular.</summary>
        [EnumName(StaticName = "Deep Shadows")]
        DeepShadows
    }
}
