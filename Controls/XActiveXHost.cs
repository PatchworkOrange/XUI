using System.ComponentModel;

namespace XUI.Controls;

/// <summary>
/// Hosts an ActiveX/COM control by CLSID or ProgID inside a themed panel, with full
/// in-place activation (via <see cref="AxHost"/>). Set <see cref="Clsid"/> or <see cref="ProgId"/>,
/// then call <see cref="LoadActiveX"/>.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Clsid), nameof(ProgId))]
[Description("Hosts an ActiveX/COM control by CLSID or ProgID with in-place activation.")]
public partial class XActiveXHost : XPanel
{
    private AxHost? _ax;
    private Guid _clsid;
    private string _progId = "";

    public XActiveXHost()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;
    }

    [Category("Behavior"), DefaultValue("00000000-0000-0000-0000-000000000000"), Description("CLSID of the ActiveX control to host. Leave empty to resolve from ProgId.")]
    public Guid Clsid
    {
        get => _clsid;
        set => _clsid = value;
    }

    [Category("Behavior"), DefaultValue(""), Description("ProgID of the control (used when Clsid is empty).")]
    public string ProgId
    {
        get => _progId;
        set => _progId = value ?? "";
    }

    /// <summary>
    /// The hosted control's RCW (null when nothing is loaded).
    /// </summary>
    [Browsable(false)]
    public object? ActiveXInstance => _ax?.GetOcx();

    /// <summary>
    /// Creates and shows the ActiveX control. Throws when the CLSID/ProgID cannot be activated.
    /// </summary>
    public void LoadActiveX()
    {
        UnloadActiveX();
        Guid clsid = _clsid;
        if (clsid == Guid.Empty && _progId.Length > 0)
        {
            var t = Type.GetTypeFromProgID(_progId);
            if (t == null)
            {
                throw new InvalidOperationException($"ProgID not found: {_progId}");
            }

            clsid = t.GUID;
        }

        if (clsid == Guid.Empty)
        {
            throw new InvalidOperationException("No CLSID or ProgID set.");
        }

        _ax = new HostAx(clsid.ToString("B")) { Dock = DockStyle.Fill };
        Controls.Add(_ax);
    }

    public void UnloadActiveX()
    {
        if (_ax == null)
        {
            return;
        }

        Controls.Remove(_ax);
        _ax.Dispose();
        _ax = null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UnloadActiveX();
        }

        base.Dispose(disposing);
    }
}
