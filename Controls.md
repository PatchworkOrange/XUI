# XUI component index

The tables cover 156 public components identified through designer, description or toolbox metadata. A type may be a child component that belongs in a collection. Its presence here does not guarantee an individual Toolbox entry. Click a type or designer name to open its source.

## Starting points

- [XControl](XUI/Controls/XControl.cs) handles shared state, animations and theme changes.
- [XForm](XUI/Forms/XForm.cs), [XToolbarForm](XUI/Forms/XToolbarForm.cs) and [XRibbonForm](XUI/Forms/XRibbonForm.cs) provide form bases.
- [ThemeManager](XUI/Theming/ThemeManager.cs) selects and registers themes. [XThemes](XUI/Theming/XThemes.cs) defines the palettes.
- [Painter](XUI/Drawing/Painter.cs) draws common borders, fills and glyphs.
- [SmartTagAttribute](XUI/Design/SmartTagAttribute.cs), [AutoList](XUI/Design/XSmartTagDesigner.AutoList.cs) and [Forward](XUI/Design/XSmartTagDesigner.AutoList.Forward.cs) implement automatic Smart Tags.

## XUI.Barcodes

| Type | Purpose | Designer |
| --- | --- | --- |
| [XBarcode](XUI/Barcodes/XBarcode.cs) | QR Code, Code 128, Code 39, EAN-13, EAN-8 and UPC-A barcodes with PNG / SVG export. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |

## XUI.Boards

| Type | Purpose | Designer |
| --- | --- | --- |
| [XKanban](XUI/Boards/XKanban.cs) | Kanban board with columns, WIP limits, swimlanes, rich cards, drag-and-drop and undo. | [XKanbanDesigner](XUI/Design/XKanbanDesigner.cs) |
| [XKanbanTimeline](XUI/Boards/XKanbanTimeline.cs) | Timeline of an XKanban's card moves, with time spent per column. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |

## XUI.Charts

| Type | Purpose | Designer |
| --- | --- | --- |
| [XBoxPlot](XUI/Charts/XBoxPlot.cs) | Box plots — median, quartiles, whiskers and outliers of several groups. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XChart](XUI/Charts/XChart.cs) | Charts — line, area, column, bar, stacked, scatter, doughnut, segmented bar. tooltips, zoom, table view. | [XChartDesigner](XUI/Design/XChartDesigner.cs) |
| [XDigitalGauge](XUI/Charts/XDigitalGauge.cs) | Seven-segment digital display. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XFunnel](XUI/Charts/XFunnel.cs) | Funnel — process stages with the share kept and the conversion between stages. | [XFunnelDesigner](XUI/Design/XFunnelDesigner.cs) |
| [XHeatmap](XUI/Charts/XHeatmap.cs) | Heatmap — a matrix of colored cells with a sequential or diverging scale. | [XHeatmapDesigner](XUI/Design/XHeatmapDesigner.cs) |
| [XLinearGauge](XUI/Charts/XLinearGauge.cs) | Linear gauge with severity fill, bands, ticks and target marker. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XRadialGauge](XUI/Charts/XRadialGauge.cs) | Radial gauge — meter arc or needle dial with bands, ticks and target. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XSankey](XUI/Charts/XSankey.cs) | Sankey diagram — flows between stages as bands sized by amount. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XSmallMultiples](XUI/Charts/XSmallMultiples.cs) | Small multiples — one panel per series on a shared scale, with a synchronized crosshair. | [XSmallMultiplesDesigner](XUI/Design/XSmallMultiplesDesigner.cs) |
| [XSparkline](XUI/Charts/XSparkline.cs) | Sparkline — line, area, column or win/loss micro chart. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XStatTile](XUI/Charts/XStatTile.cs) | KPI tile — label, value, delta with arrow, trend sparkline. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XTreemap](XUI/Charts/XTreemap.cs) | Treemap — nested rectangles sized by value, with drill-down. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |

## XUI.Controls

| Type | Purpose | Designer |
| --- | --- | --- |
| [XActiveXHost](XUI/Controls/XActiveXHost.cs) | Hosts an ActiveX/COM control by CLSID or ProgID with in-place activation. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XAudioPlayer](XUI/Controls/XAudioPlayer.cs) | Themed NAudio audio player with a built-in, timer-free transport bar. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XAvatar](XUI/Controls/XAvatar.cs) | User avatar — picture or auto-coloured initials, with an optional presence dot. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XBadge](XUI/Controls/XBadge.cs) | Small themed status/count pill that auto-sizes to its text. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XBookmarkBar](XUI/Controls/XBookmarkBar.cs) | Bookmark chip bar with add/remove gestures. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XBusyIndicator](XUI/Controls/XBusyIndicator.cs) | Animated busy/loading indicator (rotating arc, fading dots or bars). Timer-free, theme-aware. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XButton](XUI/Controls/XButton.cs) | Themed button with per-state colors, configurable corners, gradient, image and toggle support. | [XButtonDesigner](XUI/Design/XButtonDesigner.cs) |
| [XChatTranscript](XUI/Controls/XChatTranscript.cs) | Scrollable chat transcript with message bubbles. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XCheckBox](XUI/Controls/XCheckBox.cs) | Themed check box with animated check mark and optional third state. | [XCheckControlDesigner](XUI/Design/XCheckControlDesigner.cs) |
| [XCheckedListBox](XUI/Controls/XCheckedListBox.cs) | Flat themed checked list box. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XChip](XUI/Controls/XChip.cs) | Themed tag/chip with an optional close button. auto-sizes to its text. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XCircularProgress](XUI/Controls/XCircularProgress.cs) | Ring progress indicator with centre percentage. supports an indeterminate spinning mode. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XCodeEditor](XUI/Controls/XCodeEditor.cs) | Syntax-highlighting code editor for dozens of languages with find/replace and formatting. | [XCodeEditorDesigner](XUI/Design/XCodeEditorDesigner.cs) |
| [XColorWheel](XUI/Controls/XColorWheel.cs) | HSV color wheel — hue ring + saturation/value square. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XComboBox](XUI/Controls/XComboBox.cs) | Themed drop-down list with a configurable border and themed items. | [XComboBoxDesigner](XUI/Design/XComboBoxDesigner.cs) |
| [XConnectionList](XUI/Controls/XConnectionList.cs) | Live TCP/UDP connection list with filter and auto-refresh. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XContextMenuStrip](XUI/Controls/XContextMenuStrip.cs) | Themed context menu. | Host or default |
| [XDirectoryBrowser](XUI/Controls/XDirectoryBrowser.cs) | Read-only LDAP/AD browser with tree, search, attributes and CSV export. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XDisassemblyView](XUI/Controls/XDisassemblyView.cs) | Virtualized linear-sweep disassembly listing with selection and follow-branch activation. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XDomainUpDown](XUI/Controls/XDomainUpDown.cs) | Domain up-down with themed colors and a flat border. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XDropDownButton](XUI/Controls/XDropDownButton.cs) | A button that opens a drop-down menu when clicked. | Host or default |
| [XEntropyGraph](XUI/Controls/XEntropyGraph.cs) | Entropy-over-offset graph with highlight range and click-to-seek. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XFileExplorer](XUI/Controls/XFileExplorer.cs) | Advanced file explorer with tree, address bar, search and preview pane. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XFileMap](XUI/Controls/XFileMap.cs) | Proportional file-layout segment bar with click selection. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XFlatGroupBox](XUI/Controls/XFlatGroupBox.cs) | Classic flat themed group box: a bordered frame with the caption notched into the top edge. | Host or default |
| [XFlatTextBox](XUI/Controls/XFlatTextBox.cs) | Flat themed text box with an optional numeric / decimal / alphanumeric / hex input filter. | Host or default |
| [XFlowLayoutPanel](XUI/Controls/XFlowLayoutPanel.cs) | Themed flow layout panel. | Host or default |
| [XGauge](XUI/Controls/XGauge.cs) | Radial gauge with an animated needle and colored value arc. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XGlyphButton](XUI/Controls/XGlyphButton.cs) | Square icon button showing an icon-font glyph (or image), with an embedded tooltip. | Host or default |
| [XGroupBox](XUI/Controls/XGroupBox.cs) | Themed group box with a styled header. | [XPanelDesigner](XUI/Design/XPanelDesigner.cs) |
| [XHexEditor](XUI/Controls/XHexEditor.cs) | Hex editor — offset, hex bytes and characters, with caret, selection and clipboard support. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XHexViewer](XUI/Controls/XHexViewer.cs) | Scrollable hex dump viewer (offset / hex / ASCII). | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XHiddenFolderList](XUI/Controls/XHiddenFolderList.cs) | Tracked hidden-folder list with hide/unhide, verify and text persistence. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XHostsFileEditor](XUI/Controls/XHostsFileEditor.cs) | Advanced hosts file editor with validation, duplicates check and elevated save. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XIconEditor](XUI/Controls/XIconEditor.cs) | Advanced icon/cursor group editor with frame strip, pixel canvas, palette and hotspot editing. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XImageBox](XUI/Controls/XImageBox.cs) | Image viewer with alpha checkerboard, zoom/pan, animation and every common image format. | [XImageBoxDesigner](XUI/Design/XImageBoxDesigner.cs) |
| [XIPAddressTextBox](XUI/Controls/XIPAddressTextBox.cs) | Themed IPv4 address entry — four octets with dots, digit-only, 0–255, auto-advance. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XKeyCap](XUI/Controls/XKeyCap.cs) | Renders a keyboard shortcut (e.g. Ctrl+Shift+S) as themed keycaps. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XLabel](XUI/Controls/XLabel.cs) | Themed label with typographic presets (Title, Heading, Caption...). | [XLabelDesigner](XUI/Design/XLabelDesigner.cs) |
| [XLibraryViewer](XUI/Controls/XLibraryViewer.cs) | COFF .lib archive browser with member extraction. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XLine](XUI/Controls/XLine.cs) | Flat horizontal/vertical line with dash style, caps and optional gradient. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XLinkLabel](XUI/Controls/XLinkLabel.cs) | Flat themed hyperlink label. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XListBox](XUI/Controls/XListBox.cs) | Themed list box with single/multi selection, a themed scroll bar, hover tracking and owner-draw support. | [XListBoxDesigner](XUI/Design/XListBoxDesigner.cs) |
| [XMarquee](XUI/Controls/XMarquee.cs) | Smoothly scrolling text ticker (marquee). Timer-free and theme-aware. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XMenuStrip](XUI/Controls/XMenuStrip.cs) | Themed menu bar. | Host or default |
| [XPanel](XUI/Controls/XPanel.cs) | Themed container with configurable corners, border and gradient. | [XPanelDesigner](XUI/Design/XPanelDesigner.cs) |
| [XPictureBox](XUI/Controls/XPictureBox.cs) | Picture box with a flat themed border. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XPinBox](XUI/Controls/XPinBox.cs) | Segmented PIN / OTP entry with per-character cells, caret and paste. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XPixelCanvas](XUI/Controls/XPixelCanvas.cs) | Pixel-exact drawing canvas with undo, zoom, checkerboard transparency and hotspot marker. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XProcessList](XUI/Controls/XProcessList.cs) | Live process list with filter, refresh and kill. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XProgressBar](XUI/Controls/XProgressBar.cs) | Themed progress bar — continuous, segmented or marquee, with optional text. | [XProgressBarDesigner](XUI/Design/XProgressBarDesigner.cs) |
| [XRadioButton](XUI/Controls/XRadioButton.cs) | Themed radio button with animated dot. | [XCheckControlDesigner](XUI/Design/XCheckControlDesigner.cs) |
| [XRangeTrackBar](XUI/Controls/XRangeTrackBar.cs) | Range slider with two thumbs, draggable range, ticks and labels. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XRasterCanvas](XUI/Controls/XRasterCanvas.cs) | Layered raster painting canvas with brush tools and zoom/pan. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XRating](XUI/Controls/XRating.cs) | Star rating control with optional half steps, hover preview and themed colours. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XRegistryEditor](XUI/Controls/XRegistryEditor.cs) | Advanced registry editor with tree, value editing, search and undo. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XScrollBar](XUI/Controls/XScrollBar.cs) | Themed thin scroll bar that expands on hover. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XSegmentedControl](XUI/Controls/XSegmentedControl.cs) | Themed segmented control — a row of mutually-exclusive options, each with optional glyph and text. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XSeparator](XUI/Controls/XSeparator.cs) | Divider line with optional centered caption. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XShape](XUI/Controls/XShape.cs) | Flat shape control — rectangle, ellipse, triangles, diamond, star, arrows and more. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XSplitContainer](XUI/Controls/XSplitContainer.cs) | Split container with a themed splitter. | Host or default |
| [XStatusLight](XUI/Controls/XStatusLight.cs) | LED-style status lamp with optional caption and pulsing blink. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XStatusStrip](XUI/Controls/XStatusStrip.cs) | Themed status bar. | Host or default |
| [XStrataView](XUI/Controls/XStrataView.cs) | Entropy stratigraphy view for binary files. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XTabControl](XUI/Controls/XTabControl.cs) | Themed tab control with animated indicator, close buttons and any-side headers. | [XTabControlDesigner](XUI/Design/XTabControlDesigner.cs) |
| [XTableLayoutPanel](XUI/Controls/XTableLayoutPanel.cs) | Themed table layout panel. | Host or default |
| [XTabPage](XUI/Controls/XTabPage.cs) | A page hosted by XTabControl or XTabbedForm. | [XTabPageDesigner](XUI/Design/XTabPageDesigner.cs) |
| [XTextBox](XUI/Controls/XTextBox.cs) | Themed text box with placeholder, icon, clear button and focus-colored border. | [XTextBoxDesigner](XUI/Design/XTextBoxDesigner.cs) |
| [XTimelineCanvas](XUI/Controls/XTimelineCanvas.cs) | Zoomable multi-lane event timeline canvas. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XToggleSwitch](XUI/Controls/XToggleSwitch.cs) | Animated on/off toggle switch. | [XCheckControlDesigner](XUI/Design/XCheckControlDesigner.cs) |
| [XToolStrip](XUI/Controls/XToolStrip.cs) | Themed tool bar. | Host or default |
| [XToolStripCheckBox](XUI/Controls/XToolStripCheckBox.cs) | Themed check box for menus, tool bars and status bars. | Host or default |
| [XToolStripColorPicker](XUI/Controls/XToolStripColorPicker.cs) | Themed color picker for menus, tool bars and status bars. | Host or default |
| [XToolStripComboBox](XUI/Controls/XToolStripComboBox.cs) | Themed combo box for menus, tool bars and status bars. | Host or default |
| [XToolStripDatePicker](XUI/Controls/XToolStripDatePicker.cs) | Themed date picker for menus, tool bars and status bars. | Host or default |
| [XToolStripDropDownGallery](XUI/Controls/XToolStripDropDownGallery.cs) | Themed drop-down gallery (selected tile. click for the full gallery) for tool bars and status bars. | Host or default |
| [XToolStripNumericUpDown](XUI/Controls/XToolStripNumericUpDown.cs) | Themed number box for menus, tool bars and status bars. | Host or default |
| [XToolStripProgressBar](XUI/Controls/XToolStripProgressBar.cs) | Themed progress bar for tool bars and status bars. | Host or default |
| [XToolStripPushButton](XUI/Controls/XToolStripPushButton.cs) | Themed push button (with a border, like on a form) for menus, tool bars and status bars. | Host or default |
| [XToolStripRadioButton](XUI/Controls/XToolStripRadioButton.cs) | Themed radio button for menus, tool bars and status bars (radios in the same strip form one group). | Host or default |
| [XToolStripTextBox](XUI/Controls/XToolStripTextBox.cs) | Themed text box for menus, tool bars and status bars. | Host or default |
| [XToolStripTimePicker](XUI/Controls/XToolStripTimePicker.cs) | Themed time picker for menus, tool bars and status bars. | Host or default |
| [XToolStripToggleSwitch](XUI/Controls/XToolStripToggleSwitch.cs) | Themed on/off switch for menus, tool bars and status bars. | Host or default |
| [XToolStripTrackBar](XUI/Controls/XToolStripTrackBar.cs) | Themed slider for menus, tool bars and status bars (e.g. a zoom slider). | Host or default |
| [XToolTip](XUI/Controls/XToolTip.cs) | Theme-aware tooltips for controls. | [XComponentSmartTagDesigner](XUI/Design/XComponentSmartTagDesigner.cs) |
| [XTrackBar](XUI/Controls/XTrackBar.cs) | Themed slider with ticks, value tooltip and keyboard support. | [XTrackBarDesigner](XUI/Design/XTrackBarDesigner.cs) |
| [XVectorCanvas](XUI/Controls/XVectorCanvas.cs) | Interactive vector drawing canvas with shape tools and zoom/pan. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XVideoPlayer](XUI/Controls/XVideoPlayer.cs) | Themed video/audio player (DirectShow) with built-in transport bar. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |

## XUI.Diagrams

| Type | Purpose | Designer |
| --- | --- | --- |
| [XDiagram](XUI/Diagrams/XDiagram.cs) | Diagram editor — shapes, connectors, snapping, undo, layout and export. | [XDiagramDesigner](XUI/Design/XDiagramDesigner.cs) |
| [XDiagramToolbox](XUI/Diagrams/XDiagramToolbox.cs) | Shape palette to drag shapes onto an XDiagram. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |

## XUI.Docking

| Type | Purpose | Designer |
| --- | --- | --- |
| [XDockPane](XUI/Docking/XDockPane.cs) | A dockable tool window or document for XDockPanel. | [XDockPaneDesigner](XUI/Design/XDockPaneDesigner.cs) |
| [XDockPanel](XUI/Docking/XDockPanel.cs) | Visual Studio-style docking panel with tool windows, documents, auto-hide and floating. | [XDockPanelDesigner](XUI/Design/XDockPanelDesigner.cs) |

## XUI.Editors

| Type | Purpose | Designer |
| --- | --- | --- |
| [XCalendar](XUI/Editors/XCalendar.cs) | Themed month calendar with range selection, week numbers and month/year/decade views. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XColorPicker](XUI/Editors/XColorPicker.cs) | Color picker with palette, recent colors, HSV and alpha. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XDatePicker](XUI/Editors/XDatePicker.cs) | Date picker with themed calendar drop-down, optional time and nullable value. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XFontEdit](XUI/Editors/XFontEdit.cs) | Font family picker with live previews, recent fonts and search. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XLookupEdit](XUI/Editors/XLookupEdit.cs) | Searchable multi-column drop-down (lookup / checked combo). | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XMaskedTextBox](XUI/Editors/XMaskedTextBox.cs) | Themed masked text box. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XNumericUpDown](XUI/Editors/XNumericUpDown.cs) | Numeric editor with prefix/suffix, wheel, spin and drag-to-scrub. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XPathEdit](XUI/Editors/XPathEdit.cs) | File / folder path editor with browse dialog, autocomplete, drag-drop and existence check. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XPropertyGrid](XUI/Editors/XPropertyGrid.cs) | Property grid with categories, search, inline editors, UITypeEditors and multi-select. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XRating](XUI/Editors/XRating.cs) | Rating control (stars, hearts, circles) with half steps. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XRichTextEditor](XUI/Editors/XRichTextEditor.cs) | Rich text editor with a formatting toolbar, lists, images and status bar. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XSpellChecker](XUI/Editors/XSpellChecker.cs) | Check-as-you-type spelling with squiggles and suggestions (Windows spell checker or your own ISpellChecker). | [XComponentSmartTagDesigner](XUI/Design/XComponentSmartTagDesigner.cs) |
| [XTimePicker](XUI/Editors/XTimePicker.cs) | Segment-based time editor with typing, spin, wheel and drag-scrub. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XTokenEdit](XUI/Editors/XTokenEdit.cs) | Token / tag input with suggestions. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |

## XUI.Forms

| Type | Purpose | Designer |
| --- | --- | --- |
| [XTitleBarItem](XUI/Forms/XTitleBarItem.cs) | A button shown in the title bar of an XForm. | [XTitleBarItemDesigner](XUI/Design/XTitleBarItemDesigner.cs) |

## XUI.Grid

| Type | Purpose | Designer |
| --- | --- | --- |
| [XGrid](XUI/Grid/XGrid.cs) | Data grid with sorting, filtering, grouping, summaries, search and in-place editing. | [XGridDesigner](XUI/Design/XGridDesigner.cs) |

## XUI.Icons

| Type | Purpose | Designer |
| --- | --- | --- |
| [XGlyphGrid](XUI/Icons/XGlyphGrid.cs) | Virtual grid of glyphs/characters with keyboard navigation and a themed scroll bar. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XIconProvider](XUI/Icons/XIconProvider.cs) | Icon-font glyphs (with theme colours) for menu items, toolbar buttons and controls. | [XComponentSmartTagDesigner](XUI/Design/XComponentSmartTagDesigner.cs) |

## XUI.Layout

| Type | Purpose | Designer |
| --- | --- | --- |
| [XLayoutControl](XUI/Layout/XLayoutControl.cs) | Form layout with aligned labels, groups, tabs, splitters, runtime customization and saved layouts. | [XLayoutDesigner](XUI/Design/XLayoutDesigner.cs) |

## XUI.Navigation

| Type | Purpose | Designer |
| --- | --- | --- |
| [XAccordion](XUI/Navigation/XAccordion.cs) | Accordion / navigation bar with groups, badges, search and compact mode. | [XAccordionDesigner](XUI/Design/XAccordionDesigner.cs) |
| [XBreadcrumb](XUI/Navigation/XBreadcrumb.cs) | Breadcrumb path bar with child drop-downs, overflow, editing and history. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XDropDownGallery](XUI/Navigation/XDropDownGallery.cs) | Ribbon-style gallery for forms and tool bars: a row of tiles (or a button) that drops down the full gallery. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XGallery](XUI/Navigation/XGallery.cs) | Grid of image tiles with captions, groups, hover zoom, selection or check boxes, and filtering. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XListView](XUI/Navigation/XListView.cs) | List view with large icons, tiles, list and details views, groups, check boxes and sorting. | [XListViewDesigner](XUI/Design/XListViewDesigner.cs) |
| [XNativeTreeView](XUI/Navigation/XNativeTreeView.cs) | Native WinForms TreeView skinned to match XUI. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XNavigationView](XUI/Navigation/XNavigationView.cs) | Side or top navigation view with pages, like Windows 11 Settings. | [XNavigationViewDesigner](XUI/Design/XNavigationViewDesigner.cs) |
| [XNavPage](XUI/Navigation/XNavPage.cs) | A page hosted by XNavigationView. | [XNavPageDesigner](XUI/Design/XNavPageDesigner.cs) |
| [XStepper](XUI/Navigation/XStepper.cs) | Step indicator with numbered/checked circles, titles, and an animated progress line. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XSystemListView](XUI/Navigation/XSystemListView.cs) | Native ListView skinned to match XUI. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XTreeList](XUI/Navigation/XTreeList.cs) | Tree with columns — sortable, resizable, data-bound (KeyMember / ParentKeyMember). | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XTreeView](XUI/Navigation/XTreeView.cs) | Themed virtual tree view with check boxes, filtering, rename, drag-drop and data binding. | [XTreeViewDesigner](XUI/Design/XTreeViewDesigner.cs) |
| [XWizard](XUI/Navigation/XWizard.cs) | Wizard with a stepper, page headers, sliding pages and Back / Next / Finish / Cancel. | [XWizardDesigner](XUI/Design/XWizardDesigner.cs) |

## XUI.Notifications

| Type | Purpose | Designer |
| --- | --- | --- |
| [XAlertManager](XUI/Notifications/XAlertManager.cs) | Toast notifications that stack in a corner, with buttons, progress and a history store. | [XComponentSmartTagDesigner](XUI/Design/XComponentSmartTagDesigner.cs) |
| [XBadge](XUI/Notifications/XBadge.cs) | Count or text badges on the corner of any control. | [XComponentSmartTagDesigner](XUI/Design/XComponentSmartTagDesigner.cs) |
| [XInfoBar](XUI/Notifications/XInfoBar.cs) | Inline message bar with severity, title, message, action and close buttons. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XNotificationBell](XUI/Notifications/XNotificationBell.cs) | Bell button with an unread badge that opens the notification center. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XNotificationCenter](XUI/Notifications/XNotificationCenter.cs) | Notification history list grouped by day, with read state, dismiss and clear. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XNotificationStore](XUI/Notifications/XNotificationStore.cs) | Notification history shared by the alert manager, notification centers and bells. | [XComponentSmartTagDesigner](XUI/Design/XComponentSmartTagDesigner.cs) |

## XUI.Pdf

| Type | Purpose | Designer |
| --- | --- | --- |
| [XPdfViewer](XUI/Pdf/XPdfViewer.cs) | PDF viewer with thumbnails, zoom, rotate, night mode and printing. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |

## XUI.Pivot

| Type | Purpose | Designer |
| --- | --- | --- |
| [XPivotGrid](XUI/Pivot/XPivotGrid.cs) | Pivot grid — rows × columns summaries with totals, grouping, filters, drill-down and export. | [XPivotGridDesigner](XUI/Design/XPivotGridDesigner.cs) |

## XUI.Ribbon

| Type | Purpose | Designer |
| --- | --- | --- |
| [XBackstageView](XUI/Ribbon/XBackstageView.cs) | Backstage view — full-window File page with navigation tabs and commands. | [XBackstageViewDesigner](XUI/Design/XBackstageViewDesigner.cs) |
| [XRibbon](XUI/Ribbon/XRibbon.cs) | Office-style ribbon with pages, groups, large/small buttons and a Quick Access Toolbar. | [XRibbonDesigner](XUI/Design/XRibbonDesigner.cs) |

## XUI.Scheduling

| Type | Purpose | Designer |
| --- | --- | --- |
| [XGantt](XUI/Scheduling/XGantt.cs) | Project Gantt chart with task list, dependencies, auto-scheduling, critical path and baselines. | [XGanttDesigner](XUI/Design/XGanttDesigner.cs) |
| [XGanttNetwork](XUI/Scheduling/XGanttNetwork.cs) | Network (PERT) diagram of an XGantt's tasks and links, with the critical path. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XScheduler](XUI/Scheduling/XScheduler.cs) | Calendar with day, week, month, timeline and agenda views, recurrence, resources and drag-and-drop. | [XSchedulerDesigner](XUI/Design/XSchedulerDesigner.cs) |

## XUI.Spreadsheet

| Type | Purpose | Designer |
| --- | --- | --- |
| [XSpreadsheet](XUI/Spreadsheet/XSpreadsheet.cs) | Spreadsheet with formulas, formatting, frozen panes, fill handle, clipboard, sheets, undo and XLSX. | [XSpreadsheetDesigner](XUI/Design/XSpreadsheetDesigner.cs) |

## XUI.Theming

| Type | Purpose | Designer |
| --- | --- | --- |
| [XStyleManager](XUI/Theming/XStyleManager.cs) | Sets the application-wide theme. | [XStyleManagerDesigner](XUI/Design/XStyleManagerDesigner.cs) |
| [XThemeEditor](XUI/Theming/XThemeEditor.cs) | Edit, generate, contrast-check, preview and save XUI themes. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
| [XThemePreview](XUI/Theming/XThemePreview.cs) | Live miniature of an app in a theme. click an element to find the theme color it uses. | [XSmartTagDesigner](XUI/Design/XSmartTagDesigner.cs) |
