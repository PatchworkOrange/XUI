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

## Or ya know just put a control on a Winform n stuff

Use XStyleManager on a form to select a theme and override its accent without code. The library starts in Visual Studio 2026 Dark. The showcase starts in Blue Steel. Change the theme on the UI thread. Set AnimationDuration to 0 on an XControl to snap its tracked transitions to their targets. Controls with their own activity indicators or media clocks may still animate.
