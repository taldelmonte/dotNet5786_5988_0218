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


        // Property to hold the full list
        public IEnumerable<BO.OrderInList> OrderList
        {
            get { return (IEnumerable<BO.OrderInList>)GetValue(OrderListProperty); }
            set { SetValue(OrderListProperty, value); }
        }

        public static readonly DependencyProperty OrderListProperty =
            DependencyProperty.Register("OrderList", typeof(IEnumerable<BO.OrderInList>), typeof(OrderListWindow), new PropertyMetadata(null));

        public OrderListWindow()
        {
            InitializeComponent();
            RefreshList();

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
            // 1. Get List from BL
            var tempOrders = s_bl.Order.GetOrders;
            OrderList = tempOrders(requesterId);

            // 2. Re-apply Filters and Grouping
            ApplyFiltersAndGrouping();
        }

        // Helper to apply filters and grouping logic on the View
        private void ApplyFiltersAndGrouping()
        {
            if (OrderList == null) return;

            // Get the default view of the list (needed for grouping/filtering in WPF)
            ICollectionView view = CollectionViewSource.GetDefaultView(OrderList);

            // --- FILTERING ---
            view.Filter = (obj) =>
            {
                if (obj is BO.OrderInList order)
                {
                    // Filter by Status (if selected)
                    if (cbStatusFilter.SelectedItem is BO.OrderStatus selectedStatus)
                    {
                        return order.Status == selectedStatus;
                    }
                }
                return true; // No filter selected -> Show all
            };

            // --- GROUPING (Bonus) ---
            view.GroupDescriptions.Clear();
            if (chkGroupByStatus.IsChecked == true)
            {
                // Add grouping by "Status" property
                view.GroupDescriptions.Add(new PropertyGroupDescription("Status"));
            }

            view.Refresh();
        }

        // Event: Status Filter Changed
        private void cbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFiltersAndGrouping();
        }

        // Event: Clear Filter Button
        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            cbStatusFilter.SelectedItem = null;
            ApplyFiltersAndGrouping();
        }

        // Event: Group Checkbox Changed (Bonus)
        private void chkGroupByStatus_Checked(object sender, RoutedEventArgs e)
        {
            ApplyFiltersAndGrouping();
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
