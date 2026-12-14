using System.Runtime.InteropServices;

namespace XUI.Controls.DirectShow;

/// <summary>
/// IFilterGraph (strmif.h): the four base graph-builder methods. Placeholders only — XVideoPlayer calls RenderFile via IGraphBuilder.
/// </summary>
[ComImport]
[Guid("56A8689F-0AD4-11CE-B03A-0020AF0BA770")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IFilterGraph
{
    void AddFilter(object filter, string name);
    void RemoveFilter(object filter);
    void EnumFilters(out object enumFilters);
    void FindFilterByName(string name, out object filter);
}
