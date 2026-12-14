using System.ComponentModel;
using System.ComponentModel.Design;

namespace XUI.Design;

internal sealed partial class ExtraSmartTag : IDisposable
{
    private readonly IComponent _component;

    private readonly ISite _site;

    private readonly string[] _properties;

    private readonly IDesignerHost? _host;

    private readonly bool _icons;

    private DesignerActionListCollection? _lists;

    internal DesignerActionListCollection? Lists => _lists;

    private ExtraSmartTag(IComponent component, ISite site, string[] properties, bool icons = true)
    {
        _component = component;
        _site = site;
        _properties = properties;
        _icons = icons;
        _host = site.GetService(typeof(IDesignerHost)) as IDesignerHost;
        if (_host != null)
        {
            if (_host.Loading)
            {
                _host.LoadComplete += OnLoaded;
            }
            else
            {
                Attach();
            }
        }
    }

    public static ExtraSmartTag? Update(ExtraSmartTag? old, IComponent component, ISite? site, params string[] properties)
    {
        old?.Dispose();
        return (site != null && site.DesignMode) ? new ExtraSmartTag(component, site, properties) : null;
    }

    public static ExtraSmartTag? UpdatePropertiesOnly(ExtraSmartTag? old, IComponent component, ISite? site, params string[] properties)
    {
        old?.Dispose();
        return (site != null && site.DesignMode) ? new ExtraSmartTag(component, site, properties, icons: false) : null;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (_host != null)
        {
            _host.LoadComplete -= OnLoaded;
        }

        Attach();
    }

    private void Attach()
    {
        if (_site.GetService(typeof(DesignerActionService)) is DesignerActionService designerActionService)
        {
            _lists = (_icons ? new DesignerActionListCollection
            {
                new XSmartTagDesigner.AutoList(_component, _properties),
                new IconProviderActions(_component)
            } : new DesignerActionListCollection
            {
                new XSmartTagDesigner.AutoList(_component, _properties)
            });
            designerActionService.Add(_component, _lists);
        }
    }

    public void Dispose()
    {
        if (_host != null)
        {
            _host.LoadComplete -= OnLoaded;
        }

        if (_lists != null && _site.GetService(typeof(DesignerActionService)) is DesignerActionService designerActionService)
        {
            foreach (DesignerActionList list in _lists)
            {
                designerActionService.Remove(_component, list);
            }
        }

        _lists = null;
    }
}
