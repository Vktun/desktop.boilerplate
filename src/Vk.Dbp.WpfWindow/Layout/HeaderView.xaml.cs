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

namespace Dabp.WpfWindow.Layout
{
    /// <summary>
    /// HeaderView.xaml 的交互逻辑
    /// </summary>
    public partial class HeaderView : UserControl
    {
        public HeaderView()
        {
            InitializeComponent();
        }

#if ANTD_PREVIEW
        internal bool FocusNavigationSearch()
        {
            if (!IsLoaded || !IsVisible || !IsEnabled) return false;
            NavigationSearchBox.Focus();
            NavigationSearchBox.SelectAll();
            return NavigationSearchBox.IsKeyboardFocusWithin;
        }
#endif

        private void AppearanceButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { ContextMenu: { } menu } element)
            {
                menu.PlacementTarget = element;
                menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;
                menu.IsOpen = true;
            }
        }
    }
}
