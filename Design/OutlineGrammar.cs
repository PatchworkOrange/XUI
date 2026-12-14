namespace XUI.Design;

internal static class OutlineGrammar
{
    public static string Join(params string[] fields)
    {
        int num = 0;
        for (int i = 0; i < fields.Length; i++)
        {
            if (!string.IsNullOrEmpty(fields[i]))
            {
                num = i;
            }
        }

        return string.Join('|', from f in fields.Take(num + 1)
                                select f.Trim());
    }
}
