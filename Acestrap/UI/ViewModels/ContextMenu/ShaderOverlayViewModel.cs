using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Acestrap.Utility;

namespace Acestrap.UI.ViewModels.ContextMenu
{
    public class ShaderOverlayViewModel : NotifyPropertyChangedViewModel
    {
        public string GpuSummary
        {
            get
            {
                var gpu = GpuDetection.Detect();
                return $"GPU: {gpu.Name} ({gpu.Vendor})";
            }
        }

        public bool DisablePostFx
        {
            get => App.FastFlags.GetPreset("Rendering.DisablePostFx") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisablePostFx", value ? "True" : null);
        }

        public bool FixDisplayScaling
        {
            get => App.FastFlags.GetPreset("Rendering.DisableScaling") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisableScaling", value ? "True" : null);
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

        public string FrmQualityText
        {
            get => App.FastFlags.GetPreset("Rendering.FrmQuality") ?? "";
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    App.FastFlags.SetPreset("Rendering.FrmQuality", null);
                else if (int.TryParse(value, out int level) && level >= 1 && level <= 21)
                    App.FastFlags.SetPreset("Rendering.FrmQuality", level.ToString());
            }
        }

        public string ShadowIntensityText
        {
            get => App.FastFlags.GetPreset("Rendering.ShadowIntensity") ?? "";
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    App.FastFlags.SetPreset("Rendering.ShadowIntensity", null);
                else if (int.TryParse(value, out int intensity) && intensity >= 0 && intensity <= 100)
                    App.FastFlags.SetPreset("Rendering.ShadowIntensity", intensity.ToString());
            }
        }

        public ICommand SaveCommand => new RelayCommand(Save);

        private void Save()
        {
            try
            {
                App.FastFlags.Save();
                App.Settings.Save();
                Frontend.ShowBalloonTip(
                    "Acestrap",
                    "Visual settings saved. Relaunch Roblox if effects do not apply mid-session.",
                    System.Windows.Forms.ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("ShaderOverlayViewModel::Save", ex);
            }
        }
    }
}
