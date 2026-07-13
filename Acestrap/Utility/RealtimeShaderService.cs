using System.Windows;
using Acestrap.Enums;
using Acestrap.UI.Elements.ContextMenu;

namespace Acestrap.Utility
{
    /// <summary>
    /// Process-wide controller for the capture-based glossy refraction overlay.
    /// </summary>
    public static class RealtimeShaderService
    {
        private static RealtimeShaderHostWindow? _host;
        private static RealtimeShaderMode _mode = RealtimeShaderMode.Off;

        public static RealtimeShaderMode CurrentMode => _mode;
        public static bool IsRunning => _mode != RealtimeShaderMode.Off && _host is not null;

        public static void SetMode(RealtimeShaderMode mode)
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                _mode = mode;

                if (mode == RealtimeShaderMode.Off)
                {
                    _host?.Stop();
                    return;
                }

                // Color-matrix path off while realtime FX run (avoid double processing)
                FullscreenColorShaders.Reset();

                _host ??= new RealtimeShaderHostWindow();
                _host.Start(mode);
            });
        }

        public static void Stop()
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                _mode = RealtimeShaderMode.Off;
                _host?.Stop();
            });
        }

        public static void Shutdown()
        {
            try
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    _mode = RealtimeShaderMode.Off;
                    if (_host is not null)
                    {
                        _host.Stop();
                        _host.Close();
                        _host = null;
                    }
                });
            }
            catch
            {
                _host = null;
                _mode = RealtimeShaderMode.Off;
            }
        }
    }
}
