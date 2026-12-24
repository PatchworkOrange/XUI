# XUI controls for WinForms

Open **XUI.slnx** in Visual Studio 2026 with the .NET desktop development workload and the .NET 10 SDK. Restore NuGet packages and build. Set **XUI.Showcase** as the startup project to explore the controls. Use the XUI project reference alone in your application.

## Try the designer

1. Open XUI.Showcase/ShowcaseForm.cs in the Windows Forms Designer.
2. Select SampleButton in the preview panel and open its Smart Tag arrow. Try Corner shape, Corner radius, Border width and Animation (ms). Choose Rounded or a Cut shape to see the corner size take effect.
3. Use the Properties window to reset CornerShape. The result should be Rectangle. Save and reopen the form to check that edits persist. The running showcase deliberately initializes its own theme and sample settings on load.
4. Try a component with automatic Smart Tags such as XSeparator. A list can contain property names, explicit labels such as "LineThickness|Line width", or both. Unknown properties are skipped. The editor, converter and reset behavior come from the original property descriptor.
5. For collection actions, try adding a tab to XTabControl and undoing the edit. XForm, tool strips and menu strips retain their existing designer support.

The default configuration uses Microsoft.WinForms.Designer.SDK 1.6.0 for the Visual Studio designer server. The package is private to XUI. The older in-process WinForms design surface can be built separately with -p:XuiUseDesignerSdk=false. Leave the default enabled for Visual Studio. Design classes rely on the host-provided assemblies. If your application scans XUI with Assembly.GetTypes outside Visual Studio, account for missing designer dependencies or use the in-process configuration.

## Customize a control

~~~csharp
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

ThemeManager.Apply(XThemeKind.BlueSteel);
FramePacer.MaxFramesPerSecond = 60;

var save = new XButton
{
    Text = "Save",
    Style = ButtonStyle.Primary,
    CornerShape = CornerShape.Rectangle,
    BorderWidth = 1,
    AnimationDuration = 120,
    AnimationEasing = Easing.EaseOutCubic
};
~~~

Use XStyleManager on a form to select a theme and override its accent without code. The library starts in Visual Studio 2026 Dark. The showcase starts in Blue Steel. Change the theme on the UI thread. Set AnimationDuration to 0 on an XControl to snap its tracked transitions to their targets. Controls with their own activity indicators or media clocks may still animate.

## What changed

- The controls-only solution keeps the XUI namespaces, supporting models and editors. It omits the unrelated utility folders and two application references that were absent from the upload. It has no dependency on those applications. The NAudio package remains at the supplied 3.4.0-preview.2 version.
- ThemeManager.DefaultShape is a shared constant. XControl, XPanel, XComboBox and shape-aware renderers default to Rectangle. XForm uses the Square window preference. Existing explicitly assigned shapes still take precedence. Glyphs, switch thumbs and other intentionally circular elements keep their geometry.
- On forms saved with the former rounded default, the designer may have omitted the shape assignment. To keep those corners, explicitly set CornerShape to Rounded and choose the desired radius. The shared border painter now honors positive border widths, rounded to whole device pixels.
- Blue Steel has its own theme name and a charcoal window and title bar. Stranger Things now resolves through XThemeKind. Theme registration matches names without regard to case.
- The seven internal animation loops use a single on-demand frame queue per UI thread. It combines invalidations, skips hidden or disposed controls and stops when idle. FramePacer.EndFrame remains available to existing callers. Rectangular paths use direct fills and strokes in the shared painter.
- XProcessList and XConnectionList defer background refresh until visible at runtime. AutoRefresh can be turned off. XFileExplorer defers its initial drive scan. Audio and video source setters check for a design host.
- The code editor retains its undo groups and saved-position boundary. Spreadsheet statistics compute the mean once per range. PDF viewer input handlers observe asynchronous failures and report them through the viewer status.
- Native calls in the retained source use LibraryImport, including explicit Unicode entry points, Win32 BOOLs and COM pointer ownership. The existing ComImport interfaces remain. MF stream selectors and the end-of-stream flag were corrected. Player buffers are unlocked in finally blocks and the last buffered audio drains before completion.
- Rebuild consuming applications because the designer base types and some interop signatures changed. IMFAttributes.SetGUID now takes the value by readonly reference. GetAllocatedString has the native length output and a two-argument extension for existing C# call sites. For low-level use, import XUI.Controls.MediaFoundation. The MF constants are inlined into compiled callers.

## Verification

Run Verify-Windows.ps1 on an interactive Windows desktop. It builds the solution, runs 20 descriptor checks and starts the showcase briefly to test shape reset, rendering, theme changes, button events and settings. The smoke test has no media, file-management or process-control actions. A failed showcase check writes XUI.Showcase.error.log in the system temporary directory.

~~~powershell
dotnet build XUI.slnx -c Release -m:1
dotnet run --project Checks/SmartTags.csproj -c Release
dotnet run --project XUI.Showcase/XUI.Showcase.csproj -c Release --no-build -- --smoke
~~~

Checks/SmartTags.csproj links the two automatic property-list files to exercise them with the framework designer types. It is independent of the designer server. An actual Visual Studio designer session is still needed to check the arrow, pop-up editors, undo integration and persistence on your machine.

See **Controls.md** for the component index and **Verification.md** for the build and test results.
