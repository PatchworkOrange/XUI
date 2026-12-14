using System.ComponentModel;
using System.Windows.Forms.Design;
using XUI.Controls;
using XUI.Icons;
using XUI.Theming;

namespace XUI.Design;

public partial class GlyphEditor
{
    private sealed class GlyphDropDown : XControl
    {
        private readonly IWindowsFormsEditorService _svc;

        private readonly XTextBox _search = new XTextBox
        {
            PlaceholderText = "Search icons…",
            Dock = DockStyle.Top
        };

        private readonly XGlyphGrid _grid = new XGlyphGrid
        {
            Dock = DockStyle.Fill,
            CellSize = 34,
            ShowGridLines = false
        };

        private readonly XButton _none = new XButton
        {
            Text = "None",
            Style = ButtonStyle.Subtle,
            Dock = DockStyle.Left,
            Width = 80
        };

        private readonly XButton _all = new XButton
        {
            Text = "Browse all…",
            Style = ButtonStyle.Subtle,
            Dock = DockStyle.Right,
            Width = 110
        };

        public string Result { get; private set; } = "";

        public bool Committed
 { get; private set; }

        public bool BrowseAll
 { get; private set; }

        public GlyphDropDown(string current, IWindowsFormsEditorService svc)
        {
            _svc = svc;
            Size = new Size(340, 320);
            Panel panel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36
            };
            panel.Controls.Add(_none);
            panel.Controls.Add(_all);
            Controls.Add(_grid);
            Controls.Add(_search);
            Controls.Add(panel);
            _grid.SetCells(XIcons.All.Select((IconInfo i) => new GlyphCell(i.Code, i.FontName, i.Name)));
            IconInfo iconInfo = XIcons.FromGlyph(current);
            if (iconInfo != null)
            {
                _grid.SelectCode(iconInfo.Code);
            }

            _search.TextChanged += (object? _, EventArgs _) =>
            {
                Filter(_search.Text);
            };
            _grid.CellActivated += (object? _, EventArgs _) =>
            {
                CommitSelected();
            };
            _grid.MouseClick += (object? _, MouseEventArgs me) =>
            {
                if (_grid.CellAt(me.Location) >= 0)
                {
                    CommitSelected();
                }
            };
            _none.Click += (object? _, EventArgs _) =>
            {
                Result = "";
                Committed = true;
                _svc.CloseDropDown();
            };
            _all.Click += (object? _, EventArgs _) =>
            {
                BrowseAll = true;
                _svc.CloseDropDown();
            };
        }

        private void Filter(string query)
        {
            _grid.SetCells(from i in XIcons.SearchCatalog(query)
                           select new GlyphCell(i.Code, i.FontName, i.Name));
        }

        private void CommitSelected()
        {
            GlyphCell? selectedCell = _grid.SelectedCell;
            if (selectedCell.HasValue)
            {
                GlyphCell valueOrDefault = selectedCell.GetValueOrDefault();
                if (true)
                {
                    Result = valueOrDefault.Hex;
                    Committed = true;
                    _svc.CloseDropDown();
                }
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _search.Focus();
        }

        protected override void PaintControl(PaintEventArgs e)
        {
            XTheme current = ThemeManager.Current;
            using SolidBrush brush = new SolidBrush(current.Surface);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }
}
