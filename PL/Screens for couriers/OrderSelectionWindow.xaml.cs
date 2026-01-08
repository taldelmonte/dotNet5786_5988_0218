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

namespace PL.Screens_for_couriers
{
    /// <summary>
    /// Interaction logic for OrderSelectionWindow.xaml
    /// </summary>
    public partial class OrderSelectionWindow : Window
    {
        private static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        private int _courierId;

        // רשימה לשמירת הנתונים לסינון ומיון בצד הלקוח
        private List<BO.OpenOrderInList> _allOrders = new();

        public OrderSelectionWindow(int courierId)
        {
            InitializeComponent();
            _courierId = courierId;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // רישום ל-Observer של הזמנות
            // אנחנו נרשמים ל-Order כי כשהזמנה נלקחת ע"י מישהו אחר, הרשימה צריכה להתעדכן
            try
            {
                s_bl.Order.AddObserver(RefreshList);
            }
            catch { }

            RefreshList();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                s_bl.Order.RemoveObserver(RefreshList);
            }
            catch { }
        }

        private void RefreshList()
        {
            try
            {
                // שליפת רשימת ההזמנות הפתוחות הרלוונטיות לשליח (לפי ה-BL)
                // ה-BL כבר מסנן לפי מרחק מירבי של השליח
                IEnumerable<BO.OpenOrderInList> data = s_bl.Order.GetOpenOrdersForCourier(_courierId, _courierId);

                _allOrders = data.ToList();

                // הפעלת מיון ברירת מחדל (או מה שנבחר)
                ApplySort();
            }
            catch (Exception ex)
            {
                // במקרה של שגיאה (למשל אין חיבור), שלא יקרוס
            }
        }

        private void ApplySort()
        {
            // תיקון: בדיקה שהטבלה קיימת לפני שמנסים לגשת אליה
            // מונע את הקריסה בזמן שהחלון רק נבנה
            if (OrdersDataGrid == null || cmbSort == null || _allOrders == null) return;

            var list = _allOrders.AsEnumerable();

            // מיון לפי הבחירה ב-ComboBox
            switch (cmbSort.SelectedIndex)
            {
                case 0: // Air Distance (Closest First)
                    list = list.OrderBy(o => o.AirDistance);
                    break;
                case 1: // Time Left (Urgent First)
                    list = list.OrderBy(o => o.TimeLeft);
                    break;
                case 2: // Order ID
                    list = list.OrderBy(o => o.OrderId);
                    break;
            }

            // עדכון ה-DataGrid ב-Thread הראשי
            Dispatcher.Invoke(() =>
            {
                OrdersDataGrid.ItemsSource = list.ToList();
            });
        }

        private void cmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplySort();
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            RefreshList();
        }

        private void btnCollect_Click(object sender, RoutedEventArgs e)
        {
            // שליפת השורה שנלחצה
            var button = sender as Button;
            var order = button?.DataContext as BO.OpenOrderInList;

            if (order == null) return;

            // אישור פעולה
            MessageBoxResult result = MessageBox.Show(
                $"Do you want to collect Order #{order.OrderId}?\nAddress: {order.Address}",
                "Confirm Collection",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // שיוך ההזמנה לשליח (עדכון ב-BL)
                    s_bl.Order.AssignOrderToCourier(_courierId, _courierId, order.OrderId);

                    MessageBox.Show("Order assigned successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // סגירת החלון כדי לחזור לדשבורד (ששם תופיע ההזמנה ב-'Active Assignment')
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to collect order: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);

                    // רענון הרשימה - אולי מישהו אחר תפס את ההזמנה בינתיים
                    RefreshList();
                }
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
