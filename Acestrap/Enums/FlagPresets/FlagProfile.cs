namespace Acestrap.Enums.FlagPresets
{
    /// <summary>
    /// One-click FastFlag bundles. Community's most-requested Engine Settings feature
    /// (Fishstrap-style profiles), applied only via ClientAppSettings.
    /// </summary>
    public enum FlagProfile
    {
        [EnumName(FromTranslation = "Common.Default")]
        Default,

        [EnumName(StaticName = "Performance")]
        Performance,

        [EnumName(StaticName = "Balanced")]
        Balanced,

        [EnumName(StaticName = "Quality")]
        Quality
    }
}
