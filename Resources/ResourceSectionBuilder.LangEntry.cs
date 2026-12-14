namespace XUI.Resources;

public static partial class ResourceSectionBuilder
{
    private sealed record LangEntry(int LanguageId, int CodePage, byte[] Data);
}
