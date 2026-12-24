using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace XUI.Controls;

/// <summary>
/// Lamp state / colour for an <see cref="XStatusLight"/>.
/// </summary>
public enum StatusLightState
{
    Off,
    On,
    Info,
    Success,
    Warning,
    Danger
}
