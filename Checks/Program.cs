using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Design;

int checks = 0;

void Assert(bool passed, string description)
{
    if (!passed)
    {
        throw new InvalidOperationException(description);
    }

    Console.WriteLine($"Passed {++checks}  {description}");
}

static DesignerActionList Make(IComponent component, params string[] specs) =>
    new XSmartTagDesigner.AutoList(component, specs);

using var component = new TestComponent();
var list = Make(component, "BackColor", "ImageURLPath", "Missing", "Title|Custom Text",
    "Locked", "Hidden", "AllowDrop", "IPAddress", "X2Value");
var items = list.GetSortedActionItems().Cast<DesignerActionPropertyItem>().ToArray();

string[] names = ["BackColor", "ImageURLPath", "Title", "Locked", "Hidden", "AllowDrop", "IPAddress", "X2Value"];
string[] labels = ["Back Color", "Image URL Path", "Custom Text", "Locked", "Hidden", "Allow Drop", "IP Address", "X2 Value"];
Assert(items.Length == 8, "Skip missing properties");
Assert(items.Select(i => i.MemberName).SequenceEqual(names), "Keep order and names");
Assert(items.Select(i => i.DisplayName).SequenceEqual(labels), "Handle acronyms, digits and explicit labels");
Assert(items[0].Category == "Colors" && items[0].Description == "The test color.", "Category and description");

var props = TypeDescriptor.GetProperties(list);
Assert(props.Count == items.Length && props["Missing"] == null, "Dynamic properties");
Assert(props["Title"]!.DisplayName == "Custom Text", "Label metadata");
Assert(ReferenceEquals(((ICustomTypeDescriptor)list).GetPropertyOwner(props[0]), list), "Property owner");

var color = props["BackColor"]!;
Assert(color.ComponentType == list.GetType() && color.PropertyType == typeof(int), "Property types");
Assert((int)color.GetValue(list)! == 7 && !color.ShouldSerializeValue(list), "Initial value");
int changed = 0;
EventHandler notify = (_, _) => changed++;
color.AddValueChanged(list, notify);
color.SetValue(list, 42);
Assert(component.BackColor == 42 && changed == 1, "Write and notify");
color.RemoveValueChanged(list, notify);
Assert(color.CanResetValue(list) && color.ShouldSerializeValue(list), "Serialization and reset");
color.ResetValue(list);
Assert(component.BackColor == 7 && changed == 1 && !color.ShouldSerializeValue(list), "Reset and detach");
component.BackColor = 55;
Assert((int)color.GetValue(list)! == 55, "Read changes from the component");
Assert(props["Locked"]!.IsReadOnly, "Preserve read-only state");
Assert(props["AllowDrop"]!.Converter is BooleanConverter, "Boolean converter");
Assert(props["Title"]!.GetEditor(typeof(FakeEditor)) is FakeEditor, "Custom editor");
Assert(TypeDescriptor.GetProperties(list, [BrowsableAttribute.Yes])["Hidden"] == null, "Attribute filter");
Assert(Make(component).GetSortedActionItems().Count == 0, "Empty list");

using var second = new TestComponent();
var list2 = Make(second, "BackColor|Color|extra");
Assert(((DesignerActionPropertyItem)list2.GetSortedActionItems()[0]).DisplayName == "Color", "Ignore extra fields");
Assert((int)TypeDescriptor.GetProperties(list2)["BackColor"]!.GetValue(list2)! == 7, "Independent components");
Console.WriteLine($"{checks} checks passed");

public sealed class FakeEditor { }

public sealed class TestComponent : Component
{
    [DefaultValue(7), Category("Colors"), Description("The test color.")]
    public int BackColor { get; set; } = 7;

    [DefaultValue("")]
    public string ImageURLPath { get; set; } = "";

    [DefaultValue(""), Editor(typeof(FakeEditor), typeof(FakeEditor))]
    public string Title { get; set; } = "";

    public string Locked => "read only";

    [DefaultValue(false), Browsable(false)]
    public bool Hidden { get; set; }

    [DefaultValue(false)]
    public bool AllowDrop { get; set; }

    [DefaultValue("")]
    public string IPAddress { get; set; } = "";

    [DefaultValue(0)]
    public int X2Value { get; set; }
}
