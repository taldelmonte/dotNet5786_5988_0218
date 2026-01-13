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
    /// Interaction logic for OrderListWindow.xaml.
    /// Provides an administrative interface to view, filter, sort, and manage all orders in the system.
    /// </summary>
    public partial class OrderListWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Admin ID retrieved from configuration for permission-based requests
        private readonly int requesterId = s_bl.Admin.GetConfig().AdminID;// admin ID

        /// <summary>
        /// Holds the currently selected sorting option (Status, Schedule, Distance, etc.).
        /// </summary>
        public string SelectedSortOption { get; set; } = "None";


        #region Dependency Properties (WPF Data Binding)

        /// <summary>
        /// Dependency Property for the Order List. 
        /// Binding the DataGrid to this property allows for automatic UI updates when the list changes.
        /// </summary>
        public IEnumerable<BO.OrderInList> OrderList
        {
            get { return (IEnumerable<BO.OrderInList>)GetValue(OrderListProperty); }
            set { SetValue(OrderListProperty, value); }
        }

        public static readonly DependencyProperty OrderListProperty =
            DependencyProperty.Register("OrderList", typeof(IEnumerable<BO.OrderInList>), typeof(OrderListWindow), new PropertyMetadata(null));

        #endregion

        /// <summary>
        /// Constructor for the Order List Window.
        /// Supports optional parameters for initial filtering (e.g., when clicking a dashboard counter).
        /// </summary>
        /// <param name="filterField">Optional: The field to filter by on startup.</param>
        /// <param name="filterValue">Optional: The value to match for the initial filter.</param>
        public OrderListWindow(BO.OrderInListSortBy? filterField = null, object? filterValue = null)

        {
            InitializeComponent();
            // Step 1: Handle Initial Routing/Filtering
            if (filterField != null && filterValue != null)
            {
                // CASE A: Filter by Order Status (Standard status filter)
                if (filterField == BO.OrderInListSortBy.Status && filterValue is BO.OrderStatus status)
                {
                    // Setting the ComboBox triggers cbStatusFilter_SelectionChanged -> RefreshList()
                    cbStatusFilter.SelectedItem = status;
                }
                // CASE B: Custom Filter (e.g., "Late" or "On Time" from dashboard counters)
                else
                {
                    try
                    {
                        // Direct fetch of filtered list from BL
                        OrderList = s_bl.Order.GetOrders(requesterId, filterField, filterValue, BO.OrderInListSortBy.OrderId);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error loading list: {ex.Message}");
                    }

                    // Apply visual grouping for a cleaner UI
                    ApplyGroupingOnly();
                }
            }
            else
            {
                // No specific filter provided -> Standard full list load
                RefreshList();
            }

            // Step 2: Register Observer for Real-Time Updates
            // Ensures the list updates automatically if an order is picked up, delivered, or cancelled elsewhere.
            Loaded += (s, e) => s_bl.Order.AddObserver(OrderListObserver);
            Closed += (s, e) => s_bl.Order.RemoveObserver(OrderListObserver);
        }

        /// <summary>
        /// Observer callback method triggered by the BL.
        /// Synchronizes the UI thread to perform a data refresh.
        /// </summary>
        private void OrderListObserver()
        {
            Dispatcher.Invoke(() => RefreshList());
        }

        /// <summary>
        /// Main orchestrator for data retrieval.
        /// Collects current UI filters/sort options and requests a fresh list from the BL layer.
        /// </summary>
        private void RefreshList()
        {
            // 1. Prepare Filtering Parameters
            BO.OrderInListSortBy? filterField = null;
            object? filterValue = null;

            if (cbStatusFilter.SelectedItem is BO.OrderStatus selectedStatus)
            {
                filterField = BO.OrderInListSortBy.Status;
                filterValue = selectedStatus;
            }

            // 2. Prepare Sorting Parameters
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
                    sortField = BO.OrderInListSortBy.OrderId; // Default system sort
                    break;
            }

            // 3. Data Request from BL
            try
            {
                OrderList = s_bl.Order.GetOrders(requesterId, filterField, filterValue, sortField);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error fetching list: {ex.Message}");
            }

            // 4. Re-apply UI Grouping
            ApplyGroupingOnly();
        }

        /// <summary>
        /// Applies WPF CollectionView grouping logic to the DataGrid.
        /// Allows items to be grouped visually by their status.
        /// </summary>
        private void ApplyGroupingOnly()
        {
            if (OrderList == null) return;
            ICollectionView view = CollectionViewSource.GetDefaultView(OrderList);
            view.GroupDescriptions.Clear();

            // If the "Group" checkbox is checked, organize rows by Status
            if (chkGroupByStatus.IsChecked == true)
            {
                view.GroupDescriptions.Add(new PropertyGroupDescription("Status"));
            }

            view.Refresh();
        }

        // Helper to apply filters and grouping logic on the View
        private void ApplyFiltersAndGrouping()
        {
            ApplyGroupingOnly();
        }

        #region UI Event Handlers

        /// <summary>
        /// Triggers a refresh when the status filter is changed.
        /// </summary>
        private void cbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshList();
        }

        /// <summary>
        /// Triggers a refresh when the sorting method is changed.
        /// </summary>
        private void cbSortSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbSortSelector.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                SelectedSortOption = item.Tag.ToString();
                RefreshList();
            }
        }

        /// <summary>
        /// Resets all filters and sorts to default values.
        /// </summary>
        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            cbStatusFilter.SelectedItem = null;
            cbSortSelector.SelectedIndex = 0;
            SelectedSortOption = "None";

            RefreshList();
            //ApplyFiltersAndGrouping();
        }

        /// <summary>
        /// Updates the visual grouping when the checkbox is toggled.
        /// </summary>
        private void chkGroupByStatus_Checked(object sender, RoutedEventArgs e)
        {
            ApplyGroupingOnly();
        }

        /// <summary>
        /// Opens the OrderWindow in "Add Mode" (ID = 0).
        /// </summary>
        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            //MessageBox.Show("Add Button Clicked! (New Order Mode)", "Test Message");
            new OrderWindow().Show(); // Opens in Add Mode (ID=0)
        }

        /// <summary>
        /// Event handler for double-clicking a row. Opens detailed order management for the selection.
        /// </summary>
        private void dgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgOrders.SelectedItem is BO.OrderInList selectedOrder)
            {
                // Open in Update Mode
                new OrderWindow(selectedOrder.OrderId).Show();
                // MessageBox.Show($"Double Click! Selected Order ID: {selectedOrder.OrderId}", "Test Message");

            }
        }

        /// <summary>
        /// Direct action to cancel an order from the list row. 
        /// Includes confirmation and exception handling.
        /// </summary>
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

                        BO.Order fullOrder = s_bl.Order.GetOrder(requesterId, order.OrderId);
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
        #endregion
    }
}