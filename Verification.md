# Verification

## Build

The source solution targets net10.0-windows. Both projects compiled in Release with .NET SDK 10.0.405 using the Windows desktop reference pack on Linux. The rebuild produced **0 errors and 33 warnings**. The Smart Tag test project compiled separately with 0 errors and 0 warnings. Package vulnerability auditing was disabled in the build environment. The projects do not disable it.

The source archive contained unrelated application code. The baseline for type and behavior comparisons was a separate build of the original controls and their supporting files. All 688 original public top-level types in that subset remain. Rebuild dependents for the new interop and design-time signatures described in the README.

## Checks executed

| Area | Result |
| --- | --- |
| Native declarations | 49 DllImport declarations in the original subset. The delivered source has 59 LibraryImport declarations in total, including existing ones and platform-specific entry points. No DllImport declarations remain. |
| Designer metadata | 148 designer mappings resolved to public types. All 683 property names in 122 explicit Smart Tag declarations exist on their respective components. |
| Descriptor checks | 20 passed. Includes name splitting, acronym boundaries, explicit labels, unavailable properties, ordering, attribute filtering, reads, writes, reset, serialization, change notification and custom editors. |
| Managed runtime | 1,394 checks passed across type preservation, designer metadata, rectangle defaults, themes, animation endpoints, frame limits, media constants and the editor comparison below. |
| Code editor | 1,200 deterministic operations compared with the original. Returned positions, text, modified state and undo and redo availability matched. |
| Spreadsheet | 75 formula results matched the original across 15 functions and five range lengths. |

## Timing sample

The STDEV formula over 8,192 numeric cells returned 56.86910564455312 in both builds. The median time for one evaluation over seven paired runs fell from **107.687 ms to 1.478 ms**. The change computes the mean once, then sums squared deviations. The original repeated the mean calculation for each value.

These were warmed managed Release builds in one Linux process with ReadyToRun and tiered compilation disabled. The range used row numbers 1 through 8,192 and values of (row × 41 modulo 197) + 0.125. The timing excludes workbook creation. It measures one calculation and does not predict WinForms paint speed.

## Windows checks still needed

The Windows-only showcase and Visual Studio designer were cross-compiled. Interactive Smart Tag behavior, drag-and-drop, custom editors, design-time persistence, native entry points, audio and video, DPI scaling, and Windows rendering have not been run in this environment. Verify-Windows.ps1 exercises the build, descriptors and a sample of UI rendering and events on Windows. The manual designer checks are in README.md.

## Remaining build diagnostics

These are nullable reference diagnostics. The build leaves them visible. The table lists the source lines in this build.

| File | Warning count | Lines |
| --- | ---: | --- |
| [Pdf/PdfContent.cs](XUI/Pdf/PdfContent.cs) | 2 | 91, 100 |
| [Pdf/PdfCrypt.cs](XUI/Pdf/PdfCrypt.cs) | 14 | 37, 39, 41, 46, 47, 57, 62, 107, 114, 120, 126, 473, 500, 515 |
| [Pdf/PdfFile.cs](XUI/Pdf/PdfFile.cs) | 1 | 576 |
| [Pdf/PdfFont.cs](XUI/Pdf/PdfFont.cs) | 2 | 67, 111 |
| [Pdf/PdfStructure.ContentInterpreter.cs](XUI/Pdf/PdfStructure.ContentInterpreter.cs) | 1 | 274 |
| [Pdf/PdfStructure.cs](XUI/Pdf/PdfStructure.cs) | 7 | 356, 364, 960, 1334, 1802, 2043, 2050 |
| [Pdf/PdfUpdate.cs](XUI/Pdf/PdfUpdate.cs) | 6 | 67, 112, 113, 258, 267, 419 |
