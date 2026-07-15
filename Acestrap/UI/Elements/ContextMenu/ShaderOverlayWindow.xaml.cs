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

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // Title-bar X should hide, not destroy — allows F4 to reopen reliably
            if (e is not null)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }
    }
}
