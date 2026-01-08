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
    /// Interaction logic for CourierHistoryWindow.xaml
    /// </summary>
    public partial class CourierHistoryWindow : Window
    {
        private static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        private int _courierId;
        // שומרים את הרשימה המקורית המלאה כדי שנוכל תמיד לסנן ממנה מחדש
        private List<BO.ClosedDeliveryInList> _allDeliveries = new();

        public CourierHistoryWindow(int courierId)
        {
            InitializeComponent();
            _courierId = courierId;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // --- זה החלק של ה-Observer (משקיף) ---
            // נרשמים לקבלת עדכונים אוטומטיים משכבת ה-BL
            try
            {
                s_bl.Courier.AddObserver(_courierId, () => Dispatcher.Invoke(RefreshList));
            }
            catch { }

            RefreshList();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // הסרת הרישום בסגירה
            try
            {
                s_bl.Courier.RemoveObserver(_courierId, () => Dispatcher.Invoke(RefreshList));
            }
            catch { }
        }

        private void RefreshList()
        {
            try
            {
                // קבלת הנתונים הגולמיים
                IEnumerable<BO.ClosedDeliveryInList> data = s_bl.Order.GetClosedDeliveries(_courierId, _courierId);
                _allDeliveries = data.ToList();

                // הפעלת המיון והסינון שנבחרו ב-GUI
                ApplyFilterAndSort();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load history: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // פונקציה אחת שמטפלת גם בסינון וגם במיון
        private void ApplyFilterAndSort()
        {
            // תיקון: בדיקה שהטבלה קיימת לפני שמנסים לגשת אליה
            // זה מונע את הקריסה בזמן שהחלון רק נבנה
            if (HistoryDataGrid == null || _allDeliveries == null) return;

            var list = _allDeliveries.AsEnumerable();

            // 1. שלב הסינון (Filtering)
            if (cmbFilterStatus != null && cmbFilterStatus.SelectedItem != null)
            {
                BO.DeliveryEndType selectedStatus = (BO.DeliveryEndType)cmbFilterStatus.SelectedItem;
                list = list.Where(d => d.DeliveryEndType == selectedStatus);
            }

            // 2. שלב המיון (Sorting)
            if (cmbSort != null && cmbSort.SelectedIndex >= 0)
            {
                switch (cmbSort.SelectedIndex)
                {
                    case 0: // Date (Newest First)
                        list = list.OrderByDescending(d => d.OrderId);
                        break;
                    case 1: // Date (Oldest First)
                        list = list.OrderBy(d => d.OrderId);
                        break;
                    case 2: // Distance (High to Low)
                        list = list.OrderByDescending(d => d.ActualDistance ?? 0);
                        break;
                    case 3: // Distance (Low to High)
                        list = list.OrderBy(d => d.ActualDistance ?? 0);
                        break;
                }
            }

            // עדכון המסך
            HistoryDataGrid.ItemsSource = list.ToList();
        }

        // אירוע שמופעל בכל שינוי (גם בסינון וגם במיון)
        private void FilterOrSort_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilterAndSort();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            // איפוס הבחירות יגרום להפעלת האירוע Changed וממילא ירענן את הרשימה
            cmbFilterStatus.SelectedItem = null;
            cmbSort.SelectedIndex = 0; // חזרה לברירת מחדל (הכי חדש)
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
