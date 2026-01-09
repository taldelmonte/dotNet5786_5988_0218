using System;
using System.Collections.Generic;
using System.ComponentModel;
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

namespace PL.Order
{
    /// <summary>
    /// Interaction logic for OrderListWindow.xaml
    /// </summary>
    public partial class OrderListWindow : Window
    {

        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        private readonly int requesterId = s_bl.Admin.GetConfig().AdminID;// admin ID

        public string SelectedSortOption { get; set; } = "None";


        // Property to hold the full list
        public IEnumerable<BO.OrderInList> OrderList
        {
            get { return (IEnumerable<BO.OrderInList>)GetValue(OrderListProperty); }
            set { SetValue(OrderListProperty, value); }
        }

        public static readonly DependencyProperty OrderListProperty =
            DependencyProperty.Register("OrderList", typeof(IEnumerable<BO.OrderInList>), typeof(OrderListWindow), new PropertyMetadata(null));

        public OrderListWindow(BO.OrderInListSortBy? filterField = null, object? filterValue = null)
        
        {
            InitializeComponent();
            // בדיקה: האם קיבלנו הנחיה לסינון מבחוץ?
            if (filterField != null && filterValue != null)
            {
                // מקרה א': אם הסינון הוא לפי סטטוס הזמנה (שיש לו קומבו-בוקס במסך)
                // אנחנו פשוט מעדכנים את הקומבו-בוקס, והאירוע SelectionChanged כבר יעשה את העבודה
                if (filterField == BO.OrderInListSortBy.Status && filterValue is BO.OrderStatus status)
                {
                    cbStatusFilter.SelectedItem = status;
                }
                // מקרה ב': אם הסינון הוא מיוחד (כמו "באיחור" / "בזמן") שאין לו פקד במסך
                else
                {
                    try
                    {
                        // טעינה ישירה של הרשימה המסוננת
                        OrderList = s_bl.Order.GetOrders(requesterId, filterField, filterValue, BO.OrderInListSortBy.OrderId);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error loading list: {ex.Message}");
                    }

                    // הפעלת הקיבוץ (כדי שיראה יפה)
                    ApplyGroupingOnly();
                }
            }
            else
            {
                // אם לא נשלח שום פילטר - טעינה רגילה
                RefreshList();
            }

            // Register observer
            Loaded += (s, e) => s_bl.Order.AddObserver(OrderListObserver);
            Closed += (s, e) => s_bl.Order.RemoveObserver(OrderListObserver);
        }

        // Observer Trigger
        private void OrderListObserver()
        {
            Dispatcher.Invoke(() => RefreshList());
        }

        // Main Refresh Function
        private void RefreshList()
        {
            // 1. הכנת פרמטרים לסינון (Filter)
            // נבדוק מה נבחר ב-ComboBox של הסטטוס
            BO.OrderInListSortBy? filterField = null;
            object? filterValue = null;

            if (cbStatusFilter.SelectedItem is BO.OrderStatus selectedStatus)
            {
                filterField = BO.OrderInListSortBy.Status;
                filterValue = selectedStatus;
            }

            // 2. הכנת פרמטרים למיון (Sort)
            BO.OrderInListSortBy? sortField = null;

            switch (SelectedSortOption)
            {
                case "Status":
                    sortField = BO.OrderInListSortBy.Status;
                    break;
                case "Schedule":
                    sortField = BO.OrderInListSortBy.ScheduleStatus;
                    break;
                case "Distance":
                    sortField = BO.OrderInListSortBy.AirDistance;
                    break;
                case "None":
                default:
                    sortField = BO.OrderInListSortBy.OrderId; // ברירת מחדל: לפי ID
                    break;
            }

            // 3. קריאה ל-BL עם הפרמטרים
            // ה-BL אחראי להחזיר רק את הרשימה המתאימה וממוינת
            try
            {
                OrderList = s_bl.Order.GetOrders(requesterId, filterField, filterValue, sortField);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error fetching list: {ex.Message}");
            }

            // 4. החלת קיבוץ (Grouping) - נשאר ברמת התצוגה (View)
            ApplyGroupingOnly();
        }

        private void ApplyGroupingOnly()
        {
            if (OrderList == null) return;

            // קבלת ה-View של הרשימה
            ICollectionView view = CollectionViewSource.GetDefaultView(OrderList);

            // ניקוי קיבוצים קודמים
            view.GroupDescriptions.Clear();

            // אם הצ'קבוקס מסומן - הוסף קיבוץ לפי סטטוס
            if (chkGroupByStatus.IsChecked == true)
            {
                view.GroupDescriptions.Add(new PropertyGroupDescription("Status"));
            }

            view.Refresh();
        }

        // Helper to apply filters and grouping logic on the View
        private void ApplyFiltersAndGrouping()
        {
            ApplyGroupingOnly(); // הפונקציה הישנה בעצם עושה עכשיו רק קיבוץ
        }

        // Event: Status Filter Changed
        private void cbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshList();
        }
        private void cbSortSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbSortSelector.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                SelectedSortOption = item.Tag.ToString();
                RefreshList(); // קריאה מחדש ל-BL עם המיון החדש
            }
        }
        // Event: Clear Filter Button
        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            cbStatusFilter.SelectedItem = null;
            cbSortSelector.SelectedIndex = 0;
            SelectedSortOption = "None";

            RefreshList();
            //ApplyFiltersAndGrouping();
        }

        // Event: Group Checkbox Changed (Bonus)
        private void chkGroupByStatus_Checked(object sender, RoutedEventArgs e)
        {
            ApplyGroupingOnly();
        }

        // Event: Add New Order
        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            //MessageBox.Show("Add Button Clicked! (New Order Mode)", "Test Message");
            new OrderWindow().Show(); // Opens in Add Mode (ID=0)
        }

        // Event: Double Click -> Open Details
        private void dgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgOrders.SelectedItem is BO.OrderInList selectedOrder)
            {
                // Open in Update Mode
                 new OrderWindow(selectedOrder.OrderId).Show();
               // MessageBox.Show($"Double Click! Selected Order ID: {selectedOrder.OrderId}", "Test Message");

            }
        }

        // Event: Cancel Order (Bonus: Visible only if allowed)
        private void btnCancelOrder_Click(object sender, RoutedEventArgs e)
        {
            // Get the order from the button's DataContext
            var button = sender as Button;
            var order = button?.DataContext as BO.OrderInList;

            if (order != null)
            {
                MessageBoxResult result = MessageBox.Show(
                    $"Are you sure you want to CANCEL order #{order.OrderId}?",
                    "Confirm Cancellation",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        // Call BL to cancel (update status to Canceled)
                        // Assuming you have a method like UpdateOrderCancellation in BL
                        // Or you might use UpdateOrder with changed status.
                        // Here assuming a dedicated method or logic:

                        BO.Order fullOrder = s_bl.Order.GetOrder(requesterId,order.OrderId);
                        s_bl.Order.CancelOrder(requesterId, fullOrder.Id); // You need to ensure this method exists in BL!

                        MessageBox.Show("Order canceled successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                        // List will refresh automatically via Observer
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Could not cancel order: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}
