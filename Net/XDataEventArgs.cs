using System.Net;
using System.Text;

namespace XUI.Net;

public sealed class XDataEventArgs : EventArgs
{
    public byte[] Data
 { get; }

    public EndPoint? Remote
 { get; }

    public string Text => Encoding.UTF8.GetString(Data);

    public XDataEventArgs(byte[] data, EndPoint? remote = null)
    {
        Data = data;
        Remote = remote;
    }
}
