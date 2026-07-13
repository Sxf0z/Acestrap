namespace Acestrap.Enums
{
    /// <summary>
    /// Fullscreen color-matrix presets applied via Windows Magnification API
    /// (visible immediately; does not inject into Roblox).
    /// </summary>
    public enum ShaderPreset
    {
        [EnumName(StaticName = "Off (None)")]
        Off,

        [EnumName(StaticName = "Vibrant")]
        Vibrant,

        [EnumName(StaticName = "Cinematic")]
        Cinematic,

        [EnumName(StaticName = "Cool Blue")]
        Cool,

        [EnumName(StaticName = "Warm Sunset")]
        Warm,

        [EnumName(StaticName = "High Contrast")]
        HighContrast,

        [EnumName(StaticName = "Soft Glow")]
        SoftGlow,

        [EnumName(StaticName = "Clarity Boost")]
        Clarity
    }
}
