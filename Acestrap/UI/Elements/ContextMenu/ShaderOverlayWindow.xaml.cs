using System.Windows;
using Acestrap.UI.ViewModels.ContextMenu;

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
    }
}
