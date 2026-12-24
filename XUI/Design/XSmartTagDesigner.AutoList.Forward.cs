using System.ComponentModel;

namespace XUI.Design;

public partial class XSmartTagDesigner
{
    internal sealed partial class AutoList
    {
        // Use the component's descriptor for edits so its designer hooks remain active.
        private sealed class Forward : PropertyDescriptor
        {
            private readonly PropertyDescriptor _property;
            private readonly IComponent _target;
            private readonly string _display;

            public Forward(
                PropertyDescriptor property,
                IComponent target,
                string display)
                : base(property)
            {
                _property = property;
                _target = target;
                _display = display;
            }

            public override Type ComponentType => typeof(AutoList);
            public override Type PropertyType => _property.PropertyType;

            public override string DisplayName => _display;
            public override string Category => _property.Category;
            public override string Description => _property.Description;

            public override bool IsReadOnly => _property.IsReadOnly;
            public override bool SupportsChangeEvents => _property.SupportsChangeEvents;
            public override TypeConverter Converter => _property.Converter;

            public override object? GetEditor(Type editorBaseType) =>
                _property.GetEditor(editorBaseType);

            public override object? GetValue(object? component) =>
                _property.GetValue(_target);

            public override void SetValue(object? component, object? value) =>
                _property.SetValue(_target, value);

            public override bool CanResetValue(object component) =>
                _property.CanResetValue(_target);

            public override void ResetValue(object component) =>
                _property.ResetValue(_target);

            public override bool ShouldSerializeValue(object component) =>
                _property.ShouldSerializeValue(_target);

            public override void AddValueChanged(object component, EventHandler handler) =>
                _property.AddValueChanged(_target, handler);

            public override void RemoveValueChanged(object component, EventHandler handler) =>
                _property.RemoveValueChanged(_target, handler);
        }
    }
}
