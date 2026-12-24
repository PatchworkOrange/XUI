namespace XUI.Icons;

public readonly record struct UnicodeBlock(int First, int Last, string Name)
{
    public bool Contains(int code)
    {
        return code >= First && code <= Last;
    }

    public override string ToString()
    {
        return Name;
    }
}
