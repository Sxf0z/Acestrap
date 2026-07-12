namespace Acestrap.Enums
{
    public enum CursorType
    {
        [EnumSort(Order = 1)]
        [EnumName(FromTranslation = "Common.Default")]
        Default,

        [EnumSort(Order = 3)]
        From2006,

        [EnumSort(Order = 2)]
        From2013,

        /// <summary>Clean white arrow with outline (Acestrap-bundled).</summary>
        [EnumSort(Order = 4)]
        [EnumName(StaticName = "Clean (Acestrap)")]
        Clean
    }
}
