using System.Runtime.InteropServices;

namespace XUI.Controls.DirectShow;

/// <summary>
/// IGraphBuilder (strmif.h): extends IFilterGraph; RenderFile is the workhorse XVideoPlayer needs.
/// </summary>
[ComImport]
[Guid("56A868A9-0AD4-11CE-B03A-0020AF0BA770")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IGraphBuilder : IFilterGraph
{
    void Connect(object pinOut, object pinIn);
    void Render(object pinOut);
    void RenderFile(string fileName, string? playlist);
    void AddSourceFilter(string fileName, string? filterName, out object filter);
    void SetLogFile(nint logFile);
    void Abort();
    void ShouldOperationContinue();
}
