using System.Windows;
using Acestrap.Enums;
using Acestrap.Integrations;
using Acestrap.UI.Elements.About;
using Acestrap.UI.Elements.ContextMenu;
using Acestrap.UI.Utility;
using Acestrap.Utility;
// RealtimeShaderMode, RobloxWindowFinder, RealtimeShaderService via Acestrap.Enums / Utility

namespace Acestrap.UI
{
    public class NotifyIconWrapper : IDisposable
    {
        // lol who needs properly structured mvvm and xaml when you have the absolute catastrophe that this is

        private bool _disposing = false;

        private readonly System.Windows.Forms.NotifyIcon _notifyIcon;
        
        private readonly MenuContainer _menuContainer;
        
        private readonly Watcher _watcher;

        private ActivityWatcher? _activityWatcher => _watcher.ActivityWatcher;

        EventHandler? _alertClickHandler;

        private HotkeyManager? _hotkeyManager;
        private ShaderOverlayWindow? _shaderOverlay;

        public NotifyIconWrapper(Watcher watcher)
        {
            App.Logger.WriteLine("NotifyIconWrapper::NotifyIconWrapper", "Initializing notification area icon");

            _watcher = watcher;

            _notifyIcon = new(new System.ComponentModel.Container())
            {
                Icon = Properties.Resources.IconAcestrap,
                Text = App.ProjectName,
                Visible = true
            };

            _notifyIcon.MouseClick += MouseClickEventHandler;

            if (_activityWatcher is not null && App.Settings.Prop.ShowServerDetails)
                _activityWatcher.OnGameJoin += OnGameJoin;

            _menuContainer = new(_watcher);
            _menuContainer.Show();

            TryRestoreShaderPreset();
            TryInitF4Overlay();
        }

        private void TryRestoreShaderPreset()
        {
            if (!App.Settings.Prop.RestoreShaderPresetOnLaunch)
                return;

            try
            {
                if (Enum.TryParse<RealtimeShaderMode>(App.Settings.Prop.ActiveRealtimeShaderMode, out var mode)
                    && mode != RealtimeShaderMode.Off)
                {
                    // Delay slightly so Roblox window exists
                    Task.Run(async () =>
                    {
                        for (int i = 0; i < 15; i++)
                        {
                            await Task.Delay(1000);
                            if (RobloxWindowFinder.FindRobloxMainWindow() != IntPtr.Zero)
                            {
                                RealtimeShaderService.SetMode(mode);
                                App.Logger.WriteLine("NotifyIconWrapper", $"Restored realtime shader {mode}");
                                return;
                            }
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("NotifyIconWrapper::TryRestoreShaderPreset", ex);
            }
        }

        private void TryInitF4Overlay()
        {
            if (!App.Settings.Prop.EnableShaderOverlayHotkey)
            {
                App.Logger.WriteLine("NotifyIconWrapper", "F4 visual overlay hotkey disabled in settings");
                return;
            }

            try
            {
                // Use MenuContainer as HWND owner for hotkey messages (already shown, has handle).
                _hotkeyManager = new HotkeyManager(_menuContainer);
                if (_hotkeyManager.TryRegister(HotkeyManager.VkF4))
                {
                    _hotkeyManager.HotkeyPressed += (_, _) =>
                    {
                        try
                        {
                            System.Windows.Application.Current.Dispatcher.Invoke(ToggleShaderOverlay);
                        }
                        catch (Exception ex)
                        {
                            App.Logger.WriteException("NotifyIconWrapper::F4", ex);
                        }
                    };
                    App.Logger.WriteLine("NotifyIconWrapper", "Registered F4 visual overlay hotkey");
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("NotifyIconWrapper::TryInitF4Overlay", ex);
            }
        }

        private void ToggleShaderOverlay()
        {
            if (_disposing)
                return;

            // Recreate if the user closed the window (cannot Show a closed Window)
            if (_shaderOverlay is null)
            {
                _shaderOverlay = new ShaderOverlayWindow();
                _shaderOverlay.Closed += (_, _) => _shaderOverlay = null;
            }

            if (_shaderOverlay.IsVisible)
                _shaderOverlay.Hide();
            else
            {
                _shaderOverlay.Show();
                _shaderOverlay.Activate();
            }
        }

        #region Context menu
        public void MouseClickEventHandler(object? sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button != System.Windows.Forms.MouseButtons.Right)
                return;

            _menuContainer.Activate();
            _menuContainer.ContextMenu.IsOpen = true;
        }
        #endregion

        #region Activity handlers
        public async void OnGameJoin(object? sender, EventArgs e)
        {
            if (_activityWatcher is null)
                return;
            
            string? serverLocation = await _activityWatcher.Data.QueryServerLocation();

            if (string.IsNullOrEmpty(serverLocation))
            {
                ShowAlert(
                    string.Format(Strings.Dialog_Connectivity_UnableToConnect, "ipinfo.io"),
                    Strings.ActivityWatcher_LocationQueryFailed,
                    10,
                    null
                );

                return;
            }

            string title = _activityWatcher.Data.ServerType switch
            {
                ServerType.Public => Strings.ContextMenu_ServerInformation_Notification_Title_Public,
                ServerType.Private => Strings.ContextMenu_ServerInformation_Notification_Title_Private,
                ServerType.Reserved => Strings.ContextMenu_ServerInformation_Notification_Title_Reserved,
                _ => ""
            };

            ShowAlert(
                title,
                String.Format(Strings.ContextMenu_ServerInformation_Notification_Text, serverLocation),
                10,
                (_, _) => _menuContainer.ShowServerInformationWindow()
            );
        }
        #endregion

        // we may need to create our own handler for this, because this sorta sucks
        public void ShowAlert(string caption, string message, int duration, EventHandler? clickHandler)
        {
            string id = Guid.NewGuid().ToString()[..8];

            string LOG_IDENT = $"NotifyIconWrapper::ShowAlert.{id}";

            App.Logger.WriteLine(LOG_IDENT, $"Showing alert for {duration} seconds (clickHandler={clickHandler is not null})");
            App.Logger.WriteLine(LOG_IDENT, $"{caption}: {message.Replace("\n", "\\n")}");

            _notifyIcon.BalloonTipTitle = caption;
            _notifyIcon.BalloonTipText = message;

            if (_alertClickHandler is not null)
            {
                App.Logger.WriteLine(LOG_IDENT, "Previous alert still present, erasing click handler");
                _notifyIcon.BalloonTipClicked -= _alertClickHandler;
            }

            _alertClickHandler = clickHandler;
            _notifyIcon.BalloonTipClicked += clickHandler;

            _notifyIcon.ShowBalloonTip(duration);

            Task.Run(async () =>
            {
                await Task.Delay(duration * 1000);
             
                _notifyIcon.BalloonTipClicked -= clickHandler;

                App.Logger.WriteLine(LOG_IDENT, "Duration over, erasing current click handler");

                if (_alertClickHandler == clickHandler)
                    _alertClickHandler = null;
                else
                    App.Logger.WriteLine(LOG_IDENT, "Click handler has been overridden by another alert");
            });
        }

        public void Dispose()
        {
            if (_disposing)
                return;

            _disposing = true;

            App.Logger.WriteLine("NotifyIconWrapper::Dispose", "Disposing NotifyIcon");

            try
            {
                _hotkeyManager?.Dispose();
                _hotkeyManager = null;

                if (_shaderOverlay is not null)
                {
                    _menuContainer.Dispatcher.Invoke(() =>
                    {
                        _shaderOverlay.Close();
                        _shaderOverlay = null;
                    });
                }

                // Always clear overlays when Roblox session ends
                RealtimeShaderService.Shutdown();
                FullscreenColorShaders.Shutdown();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("NotifyIconWrapper::Dispose.Hotkey", ex);
            }

            _menuContainer.Dispatcher.Invoke(_menuContainer.Close);
            _notifyIcon.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}
