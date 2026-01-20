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
using PL.Helpers;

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

        // Stage 7: Mutex for synchronizing UI updates for the order list
        private readonly ObserverMutex _listMutex = new();

        #region Dependency Properties (WPF Data Binding)

        /// <summary>
        /// Dependency Property for the Order List. 
        /// Binding the DataGrid to this property allows for automatic UI updates when the list changes.
        /// </summary>

        // Order List
        public IEnumerable<BO.OrderInList> OrderList
        {
            get { return (IEnumerable<BO.OrderInList>)GetValue(OrderListProperty); }
            set { SetValue(OrderListProperty, value); }
        }

        public static readonly DependencyProperty OrderListProperty =
            DependencyProperty.Register("OrderList", typeof(IEnumerable<BO.OrderInList>), typeof(OrderListWindow), new PropertyMetadata(null));
       
        
        // Selected Status Filter (Replaces cbStatusFilter)
        public BO.OrderStatus? SelectedStatusFilter
        {
            get { return (BO.OrderStatus?)GetValue(SelectedStatusFilterProperty); }
            set { SetValue(SelectedStatusFilterProperty, value); }
        }
        public static readonly DependencyProperty SelectedStatusFilterProperty =
            DependencyProperty.Register("SelectedStatusFilter", typeof(BO.OrderStatus?), typeof(OrderListWindow),
                new PropertyMetadata(null, OnFilterChanged)); // Callback triggers RefreshList automatically


        // Is Grouping Enabled (Replaces chkGroupByStatus)
        public bool IsGroupingEnabled
        {
            get { return (bool)GetValue(IsGroupingEnabledProperty); }
            set { SetValue(IsGroupingEnabledProperty, value); }
        }
        public static readonly DependencyProperty IsGroupingEnabledProperty =
            DependencyProperty.Register("IsGroupingEnabled", typeof(bool), typeof(OrderListWindow),
                new PropertyMetadata(false, OnGroupingChanged));


        // Selected Sort Index (Replaces cbSortSelector)
        // 0=Default, 1=Status, 2=Schedule, 3=Distance
        public int SelectedSortIndex
        {
            get { return (int)GetValue(SelectedSortIndexProperty); }
            set { SetValue(SelectedSortIndexProperty, value); }
        }
        public static readonly DependencyProperty SelectedSortIndexProperty =
            DependencyProperty.Register("SelectedSortIndex", typeof(int), typeof(OrderListWindow),
                new PropertyMetadata(0, OnFilterChanged));


        // Selected Order (Replaces dgOrders.SelectedItem)
        public BO.OrderInList? SelectedOrder
        {
            get { return (BO.OrderInList?)GetValue(SelectedOrderProperty); }
            set { SetValue(SelectedOrderProperty, value); }
        }
        public static readonly DependencyProperty SelectedOrderProperty =
            DependencyProperty.Register("SelectedOrder", typeof(BO.OrderInList), typeof(OrderListWindow), new PropertyMetadata(null));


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
            // Handle Initial Routing/Filtering
            if (filterField != null && filterValue != null)
            {
                // CASE A: Filter by Order Status (Standard status filter)
                if (filterField == BO.OrderInListSortBy.Status && filterValue is BO.OrderStatus status)
                {
                    SelectedStatusFilter = status;
                }
                // CASE B: Custom Filter (e.g., "Late" or "On Time" from dashboard counters)
                else
                {
                    try
                    {
                        // Direct fetch of filtered list from BL
                        OrderList = s_bl.Order.GetOrders(requesterId, filterField, filterValue, BO.OrderInListSortBy.OrderId);
                        // Apply visual grouping for a cleaner UI
                        ApplyGroupingOnly();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error loading list: {ex.Message}");
                    }
                }
            }
            else
            {
                // No specific filter provided -> Standard full list load
                RefreshList();
            }

            // Register Observer for Real-Time Updates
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
            // Check if update is already in progress
            if (_listMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            // Execute on UI Thread
            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    RefreshList();
                }
                catch
                {
                    // Swallow exceptions during background updates
                }

                // Check for restart request
                if (await _listMutex.UnsetLoadInProgressAndCheckRestartRequested())
                {
                    OrderListObserver();
                }
            });
        }        

        /// <summary>
        /// Main orchestrator for data retrieval.
        /// Collects current UI filters/sort options and requests a fresh list from the BL layer.
        /// </summary>
        private void RefreshList()
        {
            // Prepare Filtering Parameters
            BO.OrderInListSortBy? filterField = null;
            object? filterValue = null;

            if (SelectedStatusFilter.HasValue)
            {
                filterField = BO.OrderInListSortBy.Status;
                filterValue = SelectedStatusFilter.Value;
            }

            // Prepare Sorting Parameters
            BO.OrderInListSortBy? sortField = null;

            switch (SelectedSortIndex)
            {
                case 1: sortField = BO.OrderInListSortBy.Status; break;
                case 2: sortField = BO.OrderInListSortBy.ScheduleStatus; break;
                case 3: sortField = BO.OrderInListSortBy.AirDistance; break;
                default: sortField = BO.OrderInListSortBy.OrderId; break;
            }

            // Data Request from BL
            try
            {
                OrderList = s_bl.Order.GetOrders(requesterId, filterField, filterValue, sortField);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error fetching list: {ex.Message}");
            }

            // Re-apply UI Grouping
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
            if (IsGroupingEnabled)
            {
                view.GroupDescriptions.Add(new PropertyGroupDescription("Status"));
            }
            view.Refresh();
        }

        // Called when Status or Sort changes
        private static void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is OrderListWindow window) window.RefreshList();
        }

        // Called when Group CheckBox changes
        private static void OnGroupingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is OrderListWindow window) window.ApplyGroupingOnly();
        }

        #region UI Event Handlers

        /// <summary>
        /// Resets all filters and sorts to default values.
        /// </summary>
        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            SelectedStatusFilter = null;
            SelectedSortIndex = 0;

            //RefreshList();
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
            new OrderWindow().Show(); // Opens in Add Mode (ID=0)
        }

        /// <summary>
        /// Event handler for double-clicking a row. Opens detailed order management for the selection.
        /// </summary>
        private void dgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedOrder != null)
            {
                // Open in Update Mode
                new OrderWindow(SelectedOrder.OrderId).Show();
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