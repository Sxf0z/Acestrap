using Acestrap.UI.ViewModels.Settings;

namespace Acestrap.UI.Elements.Settings.Pages
{
    public partial class ShadersPage
    {
        public ShadersPage()
        {
            DataContext = new ShadersViewModel();
            InitializeComponent();
        }
    }
}
