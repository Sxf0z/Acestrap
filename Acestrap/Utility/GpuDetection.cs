using System.Management;
using Acestrap.Enums;

namespace Acestrap.Utility
{
    /// <summary>
    /// Detects the active discrete/integrated GPU vendor for vendor-specific guidance.
    /// Never throws — failures return Unknown so the app cannot break on WMI issues.
    /// </summary>
    public static class GpuDetection
    {
        public sealed record GpuInfo(GpuVendor Vendor, string Name, string DriverVersion);

        private static GpuInfo? _cached;

        public static GpuInfo Detect()
        {
            if (_cached is not null)
                return _cached;

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterCompatibility, DriverVersion FROM Win32_VideoController");
                var controllers = searcher.Get().Cast<ManagementObject>().ToList();

                // Prefer non-Microsoft Basic Render / prefer discrete names
                var ordered = controllers
                    .Select(mo =>
                    {
                        string name = mo["Name"]?.ToString() ?? "";
                        string compat = mo["AdapterCompatibility"]?.ToString() ?? "";
                        string driver = mo["DriverVersion"]?.ToString() ?? "";
                        return (name, compat, driver, score: Score(name, compat));
                    })
                    .Where(x => !string.IsNullOrWhiteSpace(x.name))
                    .OrderByDescending(x => x.score)
                    .ToList();

                if (ordered.Count == 0)
                {
                    _cached = new GpuInfo(GpuVendor.Unknown, "Unknown GPU", "");
                    return _cached;
                }

                var best = ordered[0];
                _cached = new GpuInfo(Classify(best.name, best.compat), best.name, best.driver);
                return _cached;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GpuDetection::Detect", ex);
                _cached = new GpuInfo(GpuVendor.Unknown, "Detection failed", "");
                return _cached;
            }
        }

        private static int Score(string name, string compat)
        {
            string n = (name + " " + compat).ToLowerInvariant();
            if (n.Contains("microsoft basic") || n.Contains("remote desktop"))
                return -100;
            if (n.Contains("nvidia") || n.Contains("geforce") || n.Contains("rtx") || n.Contains("gtx") || n.Contains("quadro"))
                return 100;
            if (n.Contains("amd") || n.Contains("radeon") || n.Contains("ati "))
                return 90;
            if (n.Contains("intel") || n.Contains("uhd") || n.Contains("iris") || n.Contains("arc "))
                return 50;
            return 10;
        }

        private static GpuVendor Classify(string name, string compat)
        {
            string n = (name + " " + compat).ToLowerInvariant();
            if (n.Contains("nvidia") || n.Contains("geforce") || n.Contains("rtx") || n.Contains("gtx") || n.Contains("quadro"))
                return GpuVendor.Nvidia;
            if (n.Contains("amd") || n.Contains("radeon") || n.Contains("ati "))
                return GpuVendor.Amd;
            if (n.Contains("intel") || n.Contains("uhd") || n.Contains("iris") || n.Contains("arc "))
                return GpuVendor.Intel;
            return GpuVendor.Unknown;
        }
    }
}
