using System.Net.NetworkInformation;

namespace XUI.Net;

public sealed record XVpnAdapter(string Name, string Description, bool IsUp, NetworkInterfaceType Type, string Kind);
