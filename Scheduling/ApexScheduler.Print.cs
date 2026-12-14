using System.Drawing.Printing;
using System.Globalization;
using XUI.Pdf;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XScheduler
{
    #region Printing

    /// <summary>
    /// Draws one view of the calendar into a bitmap of <paramref name="size"/> pixels, off screen, with the same
    /// appointments, resources and settings (no navigation bar).
    /// </summary>
    public Bitmap RenderPage(SchedulerView view, DateTime date, Size size, bool lightTheme = true, bool workHoursOnly = false)
    {
        using var helper = new XScheduler
        {
            ShowNavigationBar = false,
            EnableReminders = false,
            ShowReminderWindow = false,
            TimeScale = TimeScale,
            WorkDayStart = WorkDayStart,
            WorkDayEnd = WorkDayEnd,
            WorkDays = WorkDays,
            FirstDayOfWeek = FirstDayOfWeek,
            GroupByResource = GroupByResource,
            LabelNames = LabelNames,
            TimelineDays = TimelineDays,
            AgendaDays = AgendaDays,
            ShowCurrentTime = false,
            ShowWorkHoursOnly = workHoursOnly || ShowWorkHoursOnly,
            Font = Font,
        };
        foreach (var r in Resources)
        {
            helper.Resources.Add(new XResource(r.Id, r.Name, r.ColorSlot)
            {
                Visible = r.Visible,
                Glyph = r.Glyph
            });
        }

        foreach (var a in Appointments)
        {
            helper.Appointments.Add(a.Clone());
        }

        helper.View = view;
        helper.SelectedDate = date;
        helper.Size = size;
        var bmp = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height));
        using (lightTheme ? ThemeManager.RenderWith(Theme.IsDark ? XThemes.Light : Theme) : null)
        {
            helper.BackColor = ThemeManager.Current.Window;
            helper.DrawToBitmap(bmp, new Rectangle(Point.Empty, size));
        }

        return bmp;
    }

    /// <summary>
    /// The first day of each page the options cover.
    /// </summary>
    public IReadOnlyList<DateTime> GetPrintPages(SchedulerPrintOptions? options = null)
    {
        var o = options ?? new SchedulerPrintOptions { View = _view };
        var from = (o.From ?? _date).Date;
        DateTime Start(DateTime d) => o.View switch
        {
            SchedulerView.Week or SchedulerView.WorkWeek => WeekStartOf(d),
            SchedulerView.Month => new DateTime(d.Year, d.Month, 1),
            SchedulerView.Year => new DateTime(d.Year, 1, 1),
            _ => d,
        };
        DateTime Next(DateTime d) => o.View switch
        {
            SchedulerView.Week or SchedulerView.WorkWeek => d.AddDays(7),
            SchedulerView.Month => d.AddMonths(1),
            SchedulerView.Year => d.AddYears(1),
            SchedulerView.Timeline => d.AddDays(_timelineDays),
            SchedulerView.Agenda => d.AddDays(_agendaDays),
            _ => d.AddDays(1),
        };
        var to = (o.To ?? Next(Start(from)).AddDays(-1)).Date;
        var pages = new List<DateTime>();
        for (var d = Start(from); d <= to && pages.Count < 400; d = Next(d))
        {
            pages.Add(d);
        }

        return pages;
    }

    private string PageTitle(SchedulerPrintOptions o, DateTime page)
    {
        var ci = CultureInfo.CurrentCulture;
        return o.View switch
        {
            SchedulerView.Month => page.ToString("Y", ci),
            SchedulerView.Year => page.Year.ToString(ci),
            SchedulerView.Day => page.ToString("D", ci),
            SchedulerView.Week or SchedulerView.WorkWeek => $"{page.ToString("d MMM", ci)} – {page.AddDays(6).ToString("d MMM yyyy", ci)}",
            _ => page.ToString("d MMM yyyy", ci),
        };
    }

    /// <summary>
    /// The pages as a PDF: a title line, the view drawn to fit the page, page numbers.
    /// </summary>
    public byte[] ToPdf(SchedulerPrintOptions? options = null)
    {
        var o = options ?? new SchedulerPrintOptions { View = _view };
        var page = o.Landscape
            ? new SizeF(Math.Max(o.PageSize.Width, o.PageSize.Height), Math.Min(o.PageSize.Width, o.PageSize.Height))
            : o.PageSize;
        const float margin = 30f;
        const float header = 26f;
        const float footer = 16f;
        var area = new SizeF(page.Width - 2 * margin, page.Height - 2 * margin - header - footer);
        // 96-dpi pixels for the area, so text prints at its screen point size
        var px = new Size((int)(area.Width * 96 / 72), (int)(area.Height * 96 / 72));
        var pdf = new PdfBuilder { Title = o.Title.Length > 0 ? o.Title : "Calendar" };
        var pages = GetPrintPages(o);
        for (int i = 0; i < pages.Count; i++)
        {
            var p = pdf.AddPage(page.Width, page.Height);
            if (o.Title.Length > 0)
            {
                p.Text(o.Title, margin, margin, area.Width, 20, 9, Color.DimGray, align: HorizontalAlignment.Right);
            }

            p.Text(PageTitle(o, pages[i]), margin, margin, area.Width, 20, 14, Color.Black, bold: true);
            using (var bmp = RenderPage(o.View, pages[i], px, o.LightTheme, o.WorkHoursOnly))
            {
                p.Image(bmp, margin, margin + header, area.Width, area.Height);
            }

            p.Text(
                $"Page {i + 1} of {pages.Count}",
                margin,
                page.Height - margin - footer + 2,
                area.Width,
                footer,
                8,
                Color.DimGray,
                align: HorizontalAlignment.Right);
        }

        return pdf.Build();
    }

    public void ExportPdf(string path, SchedulerPrintOptions? options = null) => File.WriteAllBytes(path, ToPdf(options));

    /// <summary>
    /// A PrintDocument with the same pages as the PDF (for your own print UI).
    /// </summary>
    public PrintDocument CreatePrintDocument(SchedulerPrintOptions? options = null)
    {
        var o = options ?? new SchedulerPrintOptions { View = _view };
        var doc = new PrintDocument { DocumentName = o.Title.Length > 0 ? o.Title : "Calendar" };
        doc.DefaultPageSettings.Landscape = o.Landscape;
        IReadOnlyList<DateTime> pages = [];
        int index = 0;
        doc.BeginPrint += (_, _) =>
        {
            pages = GetPrintPages(o);
            index = 0;
        };
        doc.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            var m = e.MarginBounds; // hundredths of an inch
            using (var tf = new Font("Segoe UI", 14f, FontStyle.Bold))
            {
                g.DrawString(PageTitle(o, pages[index]), tf, Brushes.Black, m.Left, m.Top);
            }

            float top = m.Top + 36;
            float bottom = m.Bottom - 18;
            var area = new RectangleF(m.Left, top, m.Width, bottom - top);
            using (var bmp = RenderPage(
                o.View,
                pages[index],
                new Size((int)(area.Width * 0.96f), (int)(area.Height * 0.96f)),
                o.LightTheme,
                o.WorkHoursOnly))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(bmp, area);
            }

            using (var ff = new Font("Segoe UI", 8f))
            {
                string pg = $"Page {index + 1} of {pages.Count}";
                var sz = g.MeasureString(pg, ff);
                g.DrawString(pg, ff, Brushes.DimGray, m.Right - sz.Width, m.Bottom - sz.Height);
            }

            index++;
            e.HasMorePages = index < pages.Count;
        };
        return doc;
    }

    /// <summary>
    /// Prints the calendar (with a preview first by default).
    /// </summary>
    public void Print(bool preview = true, SchedulerPrintOptions? options = null)
    {
        using var doc = CreatePrintDocument(options);
        if (preview)
        {
            using var dlg = new PrintPreviewDialog
            {
                Document = doc,
                Width = 1100,
                Height = 800,
                UseAntiAlias = true
            };
            XUI.Controls.ThemedScrollBars.Apply(dlg);
            dlg.ShowDialog(FindForm());
        }
        else
        {
            using var pd = new PrintDialog
            {
                Document = doc,
                UseEXDialog = true
            };
            if (pd.ShowDialog(FindForm()) == DialogResult.OK)
            {
                doc.Print();
            }
        }
    }

    #endregion
}
