using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Prism.Navigation.Regions;
using Vk.Dbp.AccountModule.ViewModels;

namespace Vk.Dbp.AccountModule.Views
{
    /// <summary>
    /// AdminSettingView.xaml 的交互逻辑
    /// </summary>
    public partial class AdminSettingView : UserControl, IConfirmNavigationRequest
    {
        public AdminSettingView()
        {
            InitializeComponent();
        }

        public void ConfirmNavigationRequest(NavigationContext navigationContext, Action<bool> continuationCallback)
        {
            // Prism consults the active Region view, not nested tab contents.
            // Check the named editor even if its inner tab is not selected.
            if (PermissionEditor.DataContext is PermissionManagementViewModel editor)
                editor.ConfirmNavigationRequest(navigationContext, continuationCallback);
            else
                continuationCallback(true);
        }

        public bool IsNavigationTarget(NavigationContext navigationContext) => true;
        public void OnNavigatedTo(NavigationContext navigationContext) { }
        public void OnNavigatedFrom(NavigationContext navigationContext) { }
    }
}
