using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Acestrap.Enums;
using Acestrap.Utility;

namespace Acestrap.UI.ViewModels.ContextMenu
{
    public class ShaderOverlayViewModel : NotifyPropertyChangedViewModel
    {
        private ShaderPreset _selectedPreset = FullscreenColorShaders.Current;
        private string _statusText = "Pick a preset and click Apply now.";

        public string GpuSummary
        {
            get
            {
                var gpu = GpuDetection.Detect();
                return $"GPU: {gpu.Name} ({gpu.Vendor})";
            }
        }

        public IEnumerable<ShaderPreset> Presets => Enum.GetValues<ShaderPreset>();

        public ShaderPreset SelectedPreset
        {
            get => _selectedPreset;
            set
            {
                _selectedPreset = value;
                OnPropertyChanged(nameof(SelectedPreset));
            }
        }

        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged(nameof(StatusText));
            }
        }

        public bool DisablePostFx
        {
            get => App.FastFlags.GetPreset("Rendering.DisablePostFx") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisablePostFx", value ? "True" : null);
        }

        public string TargetFpsText
        {
            get => App.FastFlags.GetPreset("Rendering.TargetFps") ?? "";
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    App.FastFlags.SetPreset("Rendering.TargetFps", null);
                else if (int.TryParse(value, out int fps) && fps >= 0 && fps <= 10000)
                    App.FastFlags.SetPreset("Rendering.TargetFps", fps.ToString());
            }
        }

        public ICommand ApplyCommand => new RelayCommand(Apply);
        public ICommand ResetCommand => new RelayCommand(Reset);
        public ICommand SaveFlagsCommand => new RelayCommand(SaveFlags);

        private void Apply()
        {
            bool ok = FullscreenColorShaders.Apply(SelectedPreset);
            if (ok)
            {
                StatusText = SelectedPreset == ShaderPreset.Off
                    ? "Filter off — colors restored."
                    : $"Applied “{SelectedPreset}”. Look at your desktop/Roblox — colors should change now.";
                try
                {
                    App.Settings.Prop.ActiveShaderPreset = SelectedPreset.ToString();
                    App.Settings.Save();
                }
                catch { /* non-fatal */ }
            }
            else
            {
                StatusText = "Failed to apply filter. MagInitialize/MagSetFullscreenColorEffect was blocked.";
            }
        }

        private void Reset()
        {
            SelectedPreset = ShaderPreset.Off;
            FullscreenColorShaders.Reset();
            StatusText = "Filter off — colors restored.";
            try
            {
                App.Settings.Prop.ActiveShaderPreset = nameof(ShaderPreset.Off);
                App.Settings.Save();
            }
            catch { /* non-fatal */ }
            OnPropertyChanged(nameof(SelectedPreset));
        }

        private void SaveFlags()
        {
            try
            {
                App.FastFlags.Save();
                App.Settings.Save();
                StatusText = "FastFlags saved (apply on next Roblox launch via Acestrap).";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("ShaderOverlayViewModel::SaveFlags", ex);
                StatusText = "Failed to save FastFlags.";
            }
        }
    }
}
