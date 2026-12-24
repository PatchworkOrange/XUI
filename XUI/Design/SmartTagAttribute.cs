namespace XUI.Design;

[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class SmartTagAttribute(params string[] properties) : Attribute
{
    public string[] Properties { get; } = properties;
}
