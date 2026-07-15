using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Acestrap.Enums;
using Acestrap.UI.Elements.ContextMenu;
using Acestrap.Utility;

namespace Acestrap.UI.ViewModels.Settings
{
    public class ShadersViewModel : NotifyPropertyChangedViewModel
    {
        private readonly GpuDetection.GpuInfo _gpu = GpuDetection.Detect();
        private RealtimeShaderMode _realtimeMode = RealtimeShaderService.CurrentMode;
        private ShaderPreset _colorPreset = FullscreenColorShaders.Current;
        private string _statusText = "Start Roblox, pick Glossy Reflections or Soft Ray-Trace Look, then click Start.";
        private static ShaderOverlayWindow? _settingsOverlay;

        public string GpuName => string.IsNullOrWhiteSpace(_gpu.Name) ? "Unknown" : _gpu.Name;

        public string GpuVendorLabel => _gpu.Vendor switch
        {
            GpuVendor.Nvidia => "NVIDIA",
            GpuVendor.Amd => "AMD",
            GpuVendor.Intel => "Intel",
            _ => "Unknown"
        };

        public string SafetySummary =>
            "Realtime effects are multi-pass shaders (SSR reflections, bloom, soft shadows) drawn over Roblox from a separate process. " +
            "Acestrap does not inject DLLs into RobloxPlayerBeta. Engine Visuals use ClientAppSettings FastFlags only.";

        public string DriverGuidance => _gpu.Vendor switch
        {
            GpuVendor.Nvidia => "NVIDIA: Alt+F3 Freestyle / Game Filters apply driver post-process without modifying Roblox. Safe companion to Acestrap overlays.",
            GpuVendor.Amd => "AMD: Adrenalin Gaming → Game Overlay / Radeon Image Sharpening & filters. External to the Roblox process.",
            GpuVendor.Intel => "Intel: Arc Control / graphics control panel game filters. External to the Roblox process.",
            _ => "Use your GPU vendor’s game filter overlay if available — it runs outside Roblox and pairs well with Acestrap."
        };

        public IEnumerable<RealtimeShaderMode> RealtimeModes => Enum.GetValues<RealtimeShaderMode>();
        public IEnumerable<ShaderPreset> ColorPresets => Enum.GetValues<ShaderPreset>();

        public RealtimeShaderMode SelectedRealtimeMode
        {
            get => _realtimeMode;
            set { _realtimeMode = value; OnPropertyChanged(nameof(SelectedRealtimeMode)); }
        }

        public ShaderPreset SelectedColorPreset
        {
            get => _colorPreset;
            set { _colorPreset = value; OnPropertyChanged(nameof(SelectedColorPreset)); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(nameof(StatusText)); }
        }

        public bool EnableF4Overlay
        {
            get => App.Settings.Prop.EnableShaderOverlayHotkey;
            set { App.Settings.Prop.EnableShaderOverlayHotkey = value; OnPropertyChanged(nameof(EnableF4Overlay)); }
        }

        public bool RestoreOnLaunch
        {
            get => App.Settings.Prop.RestoreShaderPresetOnLaunch;
            set { App.Settings.Prop.RestoreShaderPresetOnLaunch = value; OnPropertyChanged(nameof(RestoreOnLaunch)); }
        }

        public ICommand StartRealtimeCommand => new RelayCommand(StartRealtime);
        public ICommand StopRealtimeCommand => new RelayCommand(StopRealtime);
        public ICommand ApplyColorCommand => new RelayCommand(ApplyColor);
        public ICommand ResetColorCommand => new RelayCommand(ResetColor);
        public ICommand OpenOverlayCommand => new RelayCommand(OpenOverlay);
        public ICommand ApplyEngineVisualsCommand => new RelayCommand(ApplyEngineVisuals);
        public ICommand ClearEngineVisualsCommand => new RelayCommand(ClearEngineVisuals);

        private void StartRealtime()
        {
            if (SelectedRealtimeMode == RealtimeShaderMode.Off)
                SelectedRealtimeMode = RealtimeShaderMode.GlossyRefraction;

            var hwnd = RobloxWindowFinder.FindRobloxMainWindow();
            if (hwnd == IntPtr.Zero)
            {
                StatusText = "Roblox window not found. Launch Roblox with Acestrap first, then Start.";
                return;
            }

            RealtimeShaderService.SetMode(SelectedRealtimeMode);
            App.Settings.Prop.ActiveRealtimeShaderMode = SelectedRealtimeMode.ToString();
            try { App.Settings.Save(); } catch { /* ignore */ }

            StatusText = $"Running {SelectedRealtimeMode} at native resolution (surface SSR + clarity). Stop to disable.";
        }

        private void StopRealtime()
        {
            RealtimeShaderService.Stop();
            SelectedRealtimeMode = RealtimeShaderMode.Off;
            App.Settings.Prop.ActiveRealtimeShaderMode = nameof(RealtimeShaderMode.Off);
            try { App.Settings.Save(); } catch { /* ignore */ }
            StatusText = "Realtime shaders stopped.";
            OnPropertyChanged(nameof(SelectedRealtimeMode));
        }

        private void ApplyColor()
        {
            RealtimeShaderService.Stop();
            bool ok = FullscreenColorShaders.Apply(SelectedColorPreset);
            StatusText = ok
                ? $"Color filter {SelectedColorPreset} applied (whole desktop)."
                : "Color filter failed.";
            App.Settings.Prop.ActiveShaderPreset = SelectedColorPreset.ToString();
            try { App.Settings.Save(); } catch { /* ignore */ }
        }

        private void ResetColor()
        {
            FullscreenColorShaders.Reset();
            SelectedColorPreset = ShaderPreset.Off;
            StatusText = "Color filter cleared.";
            OnPropertyChanged(nameof(SelectedColorPreset));
        }

        private void OpenOverlay()
        {
            _settingsOverlay ??= new ShaderOverlayWindow();
            _settingsOverlay.Show();
            _settingsOverlay.Activate();
        }

        /// <summary>
        /// Best-effort ClientAppSettings pack for real in-engine lighting/shadows (requires relaunch).
        /// </summary>
        private void ApplyEngineVisuals()
        {
            try
            {
                // Future lighting (phase 3) — real engine shadow maps / lighting tech
                App.FastFlags.SetPreset("Rendering.Lighting.Voxel", null);
                App.FastFlags.SetPreset("Rendering.Lighting.ShadowMap", null);
                App.FastFlags.SetPreset("Rendering.Lighting.Future", "True");

                // Keep post-FX enabled for bloom-like engine effects
                App.FastFlags.SetPreset("Rendering.DisablePostFx", "False");

                // Stronger shadows when the flag is honored
                App.FastFlags.SetPreset("Rendering.ShadowIntensity", "2");

                // High FRM quality (1–21 typical); 16 is a solid quality target
                App.FastFlags.SetPreset("Rendering.FrmQuality", "16");

                // Prefer D3D11 for widest compatibility with Future lighting
                App.FastFlags.SetPreset("Rendering.Mode.Direct3D11", "True");
                App.FastFlags.SetPreset("Rendering.Mode.Vulkan", null);
                App.FastFlags.SetPreset("Rendering.Mode.OpenGL", null);

                App.FastFlags.Save();
                StatusText = "Engine quality visuals saved (Future lighting, shadows, FRM 16, post-FX on). Relaunch Roblox to apply.";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("ShadersViewModel::ApplyEngineVisuals", ex);
                StatusText = "Failed to write engine visual FastFlags.";
            }
        }

        private void ClearEngineVisuals()
        {
            try
            {
                App.FastFlags.SetPreset("Rendering.Lighting.Voxel", null);
                App.FastFlags.SetPreset("Rendering.Lighting.ShadowMap", null);
                App.FastFlags.SetPreset("Rendering.Lighting.Future", null);
                App.FastFlags.SetPreset("Rendering.DisablePostFx", null);
                App.FastFlags.SetPreset("Rendering.ShadowIntensity", null);
                App.FastFlags.SetPreset("Rendering.FrmQuality", null);
                App.FastFlags.SetPreset("Rendering.Mode.Direct3D11", null);
                App.FastFlags.SetPreset("Rendering.Mode.Vulkan", null);
                App.FastFlags.SetPreset("Rendering.Mode.OpenGL", null);
                App.FastFlags.Save();
                StatusText = "Engine visual overrides cleared. Relaunch Roblox to apply.";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("ShadersViewModel::ClearEngineVisuals", ex);
                StatusText = "Failed to clear engine visual FastFlags.";
            }
        }
    }
}
