using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Windows.Forms.Design;
#if XUI_VS_DESIGNER
using Microsoft.DotNet.DesignTools.Designers.Behaviors;
#else
using System.Windows.Forms.Design.Behavior;
#endif
using XUI.Controls;
using XUI.Forms;
using XUI.Theming;

namespace XUI.Design;

internal sealed partial class XFormDesignSupport : IDisposable
{
    private readonly XForm _form;

    private readonly ISite _site;

    private IDesignerHost? _host;

    private BehaviorService? _behavior;

    private ISelectionService? _selection;

    private Adorner? _adorner;

    private bool _attached;

    private readonly List<DesignerVerb> _verbs = new List<DesignerVerb>();

    private XFormActionList? _actions;
    private DesignerActionService? _actionService;
    private bool _ownsActionService;

    private IComponentChangeService? _changes;

    internal DesignerActionList? Actions => _actions;

    internal IReadOnlyList<DesignerVerb> Verbs => _verbs;

    internal IReadOnlyList<Glyph> Glyphs => (_adorner == null) ? new List<Glyph>() : _adorner.Glyphs.Cast<Glyph>().ToList();

    public XFormDesignSupport(XForm form, ISite site)
    {
        _form = form;
        _site = site;
        _host = site.GetService(typeof(IDesignerHost)) as IDesignerHost;
        if (_host != null)
        {
            if (_host.Loading)
            {
                _host.LoadComplete += OnLoadComplete;
            }
            else
            {
                Attach();
            }
        }
    }

    private void OnLoadComplete(object? sender, EventArgs e)
    {
        if (_host != null)
        {
            _host.LoadComplete -= OnLoadComplete;
        }

        Attach();
    }

    private void Attach()
    {
        if (_attached || _host == null || _host.RootComponent != _form)
        {
            return;
        }

        _attached = true;
        _actions = new XFormActionList(_form, this);
        _actionService = _site.GetService(typeof(DesignerActionService)) as DesignerActionService;
        _ownsActionService = _actionService == null;
        _actionService ??= new DesignerActionService(_site);
        _actionService.Add(_form, _actions);
        IDesigner? designer = _host.GetDesigner(_form);
        ComponentDesigner? designer2 = designer as ComponentDesigner;
        if (designer2 != null)
        {
            Verb("Edit title bar items…", EditItems);
            Verb("Add title bar button", () =>
            {
                AddItem(TitleBarItemStyle.Button);
            });
            Verb("Add title bar separator", () =>
            {
                AddItem(TitleBarItemStyle.Separator);
            });
        }

        _behavior = _site.GetService(typeof(BehaviorService)) as BehaviorService;
        _selection = _site.GetService(typeof(ISelectionService)) as ISelectionService;
        if (_behavior != null)
        {
            _adorner = new Adorner();
            _behavior.Adorners.Add(_adorner);
            _behavior.Synchronize += OnSynchronize;
        }

        if (_selection != null)
        {
            _selection.SelectionChanged += OnSelectionChanged;
        }

        _form.TitleBarLaidOut += OnLaidOut;
        _changes = _site.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        if (_changes != null)
        {
            _changes.ComponentChanged += OnComponentChanged;
        }

        ThemeManager.ThemeChanged += OnThemeChanged;
        SyncBackColor();
        RebuildGlyphs();
        void Verb(string text, Action run)
        {
            DesignerVerb designerVerb = new DesignerVerb(text, (object? _, EventArgs _) =>
            {
                run();
            });
            _verbs.Add(designerVerb);
            designer2.Verbs.Add(designerVerb);
        }
    }

    private void OnComponentChanged(object? sender, ComponentChangedEventArgs e)
    {
        if (e.Component == _form && e.Member?.Name == "BackColor" && _form.IsHandleCreated)
        {
            _form.BeginInvoke(SyncBackColor);
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        SyncBackColor();
        RebuildGlyphs();
    }

    internal void SyncBackColor()
    {
        if (!_form.IsDisposed)
        {
            PropertyDescriptor? propertyDescriptor = TypeDescriptor.GetProperties(_form)["BackColor"];
            if (propertyDescriptor != null && !propertyDescriptor.ShouldSerializeValue(_form))
            {
                _form.ApplyDesignerDefaultBack();
            }
        }
    }

    private void OnLaidOut()
    {
        _form.BeginInvoke(RebuildGlyphs);
    }

    private void OnSynchronize(object? sender, EventArgs e)
    {
        RebuildGlyphs();
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        _adorner?.Invalidate();
    }

    private void RebuildGlyphs()
    {
        if (_adorner == null || _behavior == null || _form.IsDisposed)
        {
            return;
        }

        _adorner.Glyphs.Clear();
        Rectangle titleRect = _form.TitleRect;
        if (titleRect.Height > 0)
        {
            Point origin;
            try
            {
                origin = _behavior.ControlToAdornerWindow(_form);
            }
            catch (Exception)
            {
                return;
            }

            foreach (TitleBarButtonInfo titleButton in _form.TitleButtons)
            {
                if (titleButton.Source is XTitleBarItem item)
                {
                    _adorner.Glyphs.Add(new ItemGlyph(this, item, Offset(titleButton.Bounds, origin)));
                }
            }

            int num = Math.Min(titleRect.Height - _form.LogicalToDeviceUnits(10), _form.LogicalToDeviceUnits(24));
            Rectangle r = new Rectangle(
                _form.LeftItemsEnd + _form.LogicalToDeviceUnits(2),
                titleRect.Top + (titleRect.Height - num) / 2,
                num,
                num);
            _adorner.Glyphs.Add(new AddGlyph(this, Offset(r, origin)));
        }

        _adorner.Invalidate();
    }

    private static Rectangle Offset(Rectangle r, Point origin)
    {
        return new Rectangle(r.X + origin.X, r.Y + origin.Y, r.Width, r.Height);
    }

    internal void Select(IComponent c)
    {
        _selection?.SetSelectedComponents(new IComponent[1] { c }, SelectionTypes.Replace);
    }

    internal bool IsSelected(IComponent c)
    {
        return _selection?.GetComponentSelected(c) ?? false;
    }

    internal XTitleBarItem? AddItem(TitleBarItemStyle style, TitleBarItemAlignment alignment = TitleBarItemAlignment.Left)
    {
        if (_host == null)
        {
            return null;
        }

        using var transaction = _host.CreateTransaction("Add title bar item");
        var item = (XTitleBarItem)_host.CreateComponent(typeof(XTitleBarItem), UniqueName("titleBarItem"));
        var properties = TypeDescriptor.GetProperties(item);
        properties[nameof(item.Style)]?.SetValue(item, style);
        properties[nameof(item.Alignment)]?.SetValue(item, alignment);

        if (style != TitleBarItemStyle.Separator)
        {
            string text = style switch
            {
                TitleBarItemStyle.Toggle => "Toggle",
                TitleBarItemStyle.DropDown => "Menu",
                _ => "Button",
            };
            properties[nameof(item.Text)]?.SetValue(item, text);
        }

        int order = _form.TitleBarItems.Where(i => i.Alignment == alignment)
            .Select(i => i.Order + 1).DefaultIfEmpty(0).Max();
        if (order > 0)
        {
            properties[nameof(item.Order)]?.SetValue(item, order);
        }

        properties[nameof(item.Form)]?.SetValue(item, _form);
        transaction.Commit();
        Select(item);
        return item;
    }

    private string UniqueName(string stem)
    {
        var container = DesignerHelpers.RequireHost(_site).Container;
        if (_site.GetService(typeof(INameCreationService)) is INameCreationService nameCreationService)
        {
            return nameCreationService.CreateName(container, typeof(XTitleBarItem));
        }

        int num = 1;
        while (container.Components[stem + num] != null)
        {
            num++;
        }

        return stem + num;
    }

    internal void ShowCode(XTitleBarItem item)
    {
        if (!(_site.GetService(typeof(IEventBindingService)) is IEventBindingService eventBindingService))
        {
            return;
        }

        EventDescriptor? defaultEvent = TypeDescriptor.GetDefaultEvent(item);
        if (defaultEvent != null)
        {
            PropertyDescriptor eventProperty = eventBindingService.GetEventProperty(defaultEvent);
            if (eventProperty.GetValue(item) == null)
            {
                eventProperty.SetValue(item, eventBindingService.CreateUniqueMethodName(item, defaultEvent));
            }

            eventBindingService.ShowCode(item, defaultEvent);
        }
    }

    internal void ShowAddMenu(Point screen)
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        Add("Button", TitleBarItemStyle.Button);
        Add("Toggle button", TitleBarItemStyle.Toggle);
        Add("Drop-down", TitleBarItemStyle.DropDown);
        Add("Separator", TitleBarItemStyle.Separator);
        menu.Items.Add(new ToolStripSeparator());
        Add("Button on the right", TitleBarItemStyle.Button, TitleBarItemAlignment.Right);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Edit title bar items…", null, (object? _, EventArgs _) =>
        {
            EditItems();
        });
        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            menu.BeginInvoke(menu.Dispose);
        };
        menu.Show(screen);
        void Add(string text, TitleBarItemStyle s, TitleBarItemAlignment a = TitleBarItemAlignment.Left)
        {
            menu.Items.Add(text, null, (object? _, EventArgs _) =>
            {
                AddItem(s, a);
            });
        }
    }

    internal void EditItems()
    {
        if (_host == null)
        {
            return;
        }

        using DesignerTransaction designerTransaction = _host.CreateTransaction("Edit title bar items");
        using TitleBarItemsEditorForm titleBarItemsEditorForm = new TitleBarItemsEditorForm(_form, this, _host);
        DialogResult dialogResult = ((_site.GetService(typeof(IUIService)) is IUIService iUIService)
            ? iUIService.ShowDialog(titleBarItemsEditorForm)
            : titleBarItemsEditorForm.ShowDialog());
        if (dialogResult == DialogResult.Cancel && titleBarItemsEditorForm.Changed)
        {
            designerTransaction.Cancel();
        }
        else
        {
            designerTransaction.Commit();
        }
    }

    public void Dispose()
    {
        if (_host != null)
        {
            _host.LoadComplete -= OnLoadComplete;
        }

        _form.TitleBarLaidOut -= OnLaidOut;
        ThemeManager.ThemeChanged -= OnThemeChanged;
        if (_changes != null)
        {
            _changes.ComponentChanged -= OnComponentChanged;
        }

        if (_selection != null)
        {
            _selection.SelectionChanged -= OnSelectionChanged;
        }

        if (_behavior != null)
        {
            _behavior.Synchronize -= OnSynchronize;
            if (_adorner != null)
            {
                _behavior.Adorners.Remove(_adorner);
            }
        }

        if (_host?.GetDesigner(_form) is ComponentDesigner componentDesigner)
        {
            foreach (DesignerVerb verb in _verbs)
            {
                componentDesigner.Verbs.Remove(verb);
            }
        }

        if (_actions != null)
        {
            _actionService?.Remove(_form, _actions);
            _actions = null;
        }

        if (_ownsActionService)
        {
            _actionService?.Dispose();
        }

        _actionService = null;
    }

    internal void ShowAddMenuAt(Rectangle adornerBounds)
    {
        if (_behavior != null)
        {
            var position = new Point(adornerBounds.Left, adornerBounds.Bottom);
#if XUI_VS_DESIGNER
            Point screen = _behavior.AdornerWindowToScreen(position);
#else
            Point screen = _behavior.AdornerWindowPointToScreen(position);
#endif
            ShowAddMenu(screen);
        }
    }
}
