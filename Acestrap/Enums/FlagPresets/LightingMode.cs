namespace Acestrap.Enums.FlagPresets
{
    public enum LightingMode
    {
        [EnumName(FromTranslation = "Common.Automatic")]
        Default,

        [EnumName(StaticName = "Voxel")]
        Voxel,

        [EnumName(StaticName = "ShadowMap")]
        ShadowMap,

        [EnumName(StaticName = "Future")]
        Future
    }
}
