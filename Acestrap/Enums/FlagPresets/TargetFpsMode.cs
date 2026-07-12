namespace Acestrap.Enums.FlagPresets
{
    public enum TargetFpsMode
    {
        [EnumName(FromTranslation = "Common.Automatic")]
        Automatic,

        [EnumName(StaticName = "60 FPS")]
        Fps60,

        [EnumName(StaticName = "120 FPS")]
        Fps120,

        [EnumName(StaticName = "144 FPS")]
        Fps144,

        [EnumName(StaticName = "240 FPS")]
        Fps240,

        [EnumName(StaticName = "360 FPS")]
        Fps360,

        [EnumName(StaticName = "Unlimited (high cap)")]
        Unlimited
    }
}
