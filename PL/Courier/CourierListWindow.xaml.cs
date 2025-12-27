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
using System.Windows.Shapes;

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierListWindow.xaml
    /// </summary>
    public partial class CourierListWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        public CourierListWindow()
        {
            InitializeComponent();
        }

        // ==========================================
        // Dependency Property for the List
        // ==========================================

        public IEnumerable<BO.Courier> CourierList
        {
            get { return (IEnumerable<BO.Courier>)GetValue(CourierListProperty); }
            set { SetValue(CourierListProperty, value); }
        }

        // Using a DependencyProperty as the backing store for CourierList. 
        // This enables animation, styling, binding, etc...
        public static readonly DependencyProperty CourierListProperty =
            DependencyProperty.Register("CourierList", typeof(IEnumerable<BO.Courier>), typeof(CourierListWindow), new PropertyMetadata(null));
    }
}
