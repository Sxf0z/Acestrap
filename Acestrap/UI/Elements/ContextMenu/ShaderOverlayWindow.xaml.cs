using System.Windows;
using Acestrap.UI.ViewModels.ContextMenu;
using Acestrap.Utility;

namespace Acestrap.UI.Elements.ContextMenu
{
    public partial class ShaderOverlayWindow
    {
        public ShaderOverlayWindow()
        {
            DataContext = new ShaderOverlayViewModel();
            InitializeComponent();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Hide();

        private void Window_Closed(object sender, EventArgs e)
        {
            // Do not force Reset on hide — user may want effect while menu is closed.
            // Full shutdown happens when the watcher disposes.
        }
    }
}
