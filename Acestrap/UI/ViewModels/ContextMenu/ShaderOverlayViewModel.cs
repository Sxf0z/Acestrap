using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Acestrap.Enums;
using Acestrap.Utility;

namespace Acestrap.UI.ViewModels.ContextMenu
{
    public class ShaderOverlayViewModel : NotifyPropertyChangedViewModel
    {
        private RealtimeShaderMode _mode = RealtimeShaderService.CurrentMode;
        private string _statusText = "Pick Glossy Reflections or Soft Ray-Trace Look, then Start.";

        public string GpuSummary
        {
            get
            {
                var gpu = GpuDetection.Detect();
                return $"GPU: {gpu.Name} ({gpu.Vendor})";
            }
        }

        public IEnumerable<RealtimeShaderMode> RealtimeModes => Enum.GetValues<RealtimeShaderMode>();

        public RealtimeShaderMode SelectedMode
        {
            get => _mode;
            set { _mode = value; OnPropertyChanged(nameof(SelectedMode)); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(nameof(StatusText)); }
        }

        public ICommand StartCommand => new RelayCommand(Start);
        public ICommand StopCommand => new RelayCommand(Stop);

        private void Start()
        {
            if (SelectedMode == RealtimeShaderMode.Off)
                SelectedMode = RealtimeShaderMode.GlossyRefraction;

            if (RobloxWindowFinder.FindRobloxMainWindow() == IntPtr.Zero)
            {
                StatusText = "Roblox not found — launch the game first.";
                return;
            }

            RealtimeShaderService.SetMode(SelectedMode);
            App.Settings.Prop.ActiveRealtimeShaderMode = SelectedMode.ToString();
            try { App.Settings.Save(); } catch { /* ignore */ }
            StatusText = $"Live: {SelectedMode} (SSR + gloss + bloom + soft shadows).";
        }

        private void Stop()
        {
            RealtimeShaderService.Stop();
            SelectedMode = RealtimeShaderMode.Off;
            StatusText = "Stopped.";
            OnPropertyChanged(nameof(SelectedMode));
        }
    }
}
