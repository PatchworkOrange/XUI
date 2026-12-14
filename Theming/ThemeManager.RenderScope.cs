namespace XUI.Theming;

public static partial class ThemeManager
{
    private sealed class RenderScope(XTheme? previous) : IDisposable
    {
        private bool _done;

        public void Dispose()
        {
            if (_done)
            {
                return;
            }

            _done = true;
            _renderOverride = previous;
        }
    }
}
