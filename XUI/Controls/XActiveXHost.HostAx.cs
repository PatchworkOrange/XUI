namespace XUI.Controls;

public partial class XActiveXHost
{
    // AxHost's CLSID constructor is protected; this host is the public façade.
    private sealed class HostAx(string clsid) : AxHost(clsid);
}
