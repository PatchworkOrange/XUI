# XUI controls for WinForms
Free Open Source Winform Controls made with .Net Core (10)

159 Components/Controls and custom Winforms and a decent amount of audio/ image formats
ActiveX, WPF, and WinUI control hosting

Next additions (and possibly more components) woul be extensive coverage of
    * Audio formats (covers the masics so far)
    * Document Formats (txt, 23 programing languages, *.doc/*.docx, spreadsheet, and PDF already included)
    * Image Formats (already supports 12 or so)
    * Video Formats (Basics already covered)
    * Already has some PE/Resource included - I entend to expand that as well
    
Trying to do away with expsensive control librarys. added a bunch of controls I made over the years
with a little "(AI) cleaup / documentation". which fixed a few problems and made a few :/ 

radom thrown on a form has 13 themes just a "rust" my fav theme - themed form with random placed controls
<img width="2467" height="1531" alt="image" src="https://github.com/user-attachments/assets/726f4e90-dea0-4cf4-ba64-b586b9f2a788" />

dark
<img width="2499" height="1453" alt="image" src="https://github.com/user-attachments/assets/23ed83cc-ffa8-48a2-9fb2-f6c876c9e18f" />

80s (sister christian) lol
<img width="2523" height="1480" alt="image" src="https://github.com/user-attachments/assets/aea226c6-e6c7-4335-832a-04dfa8c7eb10" />


## Custom Form

~~~csharp
// Standard normal Winform inheritance
public partial class XForm : Form

// Custom inheritance
using XUI.Forms;

// XForm
public partial class FormName : XForm

// Ribbon
public partial class FormName : XRibbonForm

// Toolbar Form
public partial class FormName : XToolbar

// Tabbed Document Form
public partial class FormName : XTabbled Form

// Navigation 
public partial class FormName : XNavigationForm

~~~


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
