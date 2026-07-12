using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Acestrap.UI.ViewModels.Settings;

namespace Acestrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for AcestrapPage.xaml
    /// </summary>
    public partial class AcestrapPage
    {
        public AcestrapPage()
        {
            DataContext = new AcestrapViewModel();
            InitializeComponent();
        }
    }
}
