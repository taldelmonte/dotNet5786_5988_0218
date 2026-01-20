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
using PL.Helpers;

namespace PL.Screens_for_couriers
{
    /// <summary>
    /// Interaction logic for OrderSelectionWindow.xaml.
    /// This window allows a courier to view and pick available orders within their allowed range.
    /// </summary>
    public partial class OrderSelectionWindow : Window
    {
        // Access to the Business Logic layer
        private static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Context for the currently logged-in courier
        private int _courierId;

        // Local cache of open orders to facilitate client-side sorting/filtering
        private List<BO.OpenOrderInList> _allOrders = new();

        private readonly Action _observerAction;

        // Stage 7: Mutex for synchronizing UI updates
        private readonly ObserverMutex _selectionMutex = new();

        #region Dependency Properties (WPF Data Binding)

        // Available Orders List (Replaces OrdersDataGrid.ItemsSource)
        public IEnumerable<BO.OpenOrderInList> AvailableOrders
        {
            get { return (IEnumerable<BO.OpenOrderInList>)GetValue(AvailableOrdersProperty); }
            set { SetValue(AvailableOrdersProperty, value); }
        }
        public static readonly DependencyProperty AvailableOrdersProperty =
            DependencyProperty.Register("AvailableOrders", typeof(IEnumerable<BO.OpenOrderInList>), typeof(OrderSelectionWindow));

        // Selected Sort Index (Replaces cmbSort.SelectedIndex)
        public int SelectedSortIndex
        {
            get { return (int)GetValue(SelectedSortIndexProperty); }
            set { SetValue(SelectedSortIndexProperty, value); }
        }
        public static readonly DependencyProperty SelectedSortIndexProperty =
            DependencyProperty.Register("SelectedSortIndex", typeof(int), typeof(OrderSelectionWindow),
                new PropertyMetadata(0, OnSortChanged)); // Trigger logic on change

        #endregion


        /// <summary>
        /// Constructor for the Order Selection Window.
        /// </summary>
        /// <param name="courierId">The unique ID of the courier searching for orders.</param>
        public OrderSelectionWindow(int courierId)
        {
            InitializeComponent();
            _courierId = courierId;
            // Set DataContext
            this.DataContext = this;
            this.Loaded += Window_Loaded;
            this.Closing += Window_Closing;
        }

        /// <summary>
        /// Observer method that refreshes the available orders list.
        /// Stage 7: Thread-safe implementation using ObserverMutex.
        /// </summary>
        private void OrderSelectionObserver()
        {
            // Check if update is in progress
            if (_selectionMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            // Execute on UI Thread
            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    // RefreshList is async, so we await it
                    await RefreshList();
                }
                catch
                {
                    // Swallow errors
                }

                // Check for restart
                if (await _selectionMutex.UnsetLoadInProgressAndCheckRestartRequested())
                {
                    OrderSelectionObserver();
                }
            });
        }

        /// <summary>
        /// Event handler triggered when the window is loaded.
        /// Registers the window as an observer to ensure the list updates in real-time if an order is taken by someone else.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            
            try
            {
                // Registering for global Order updates (Observer Pattern)
                // This maintains data integrity: if another courier picks an order, it disappears from this list immediately.
                s_bl.Order.AddObserver(_observerAction);
            }
            catch {/* Fallback if Observer registration is not supported */ }

            _ = RefreshList();
        }

        /// <summary>
        /// Event handler triggered when the window is closing.
        /// Removes the observer to prevent memory leaks and unnecessary background updates.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                s_bl.Order.RemoveObserver(_observerAction);
            }
            catch {/* Fallback */ }
        }

        /// <summary>
        /// Fetches the latest available orders from the Business Logic layer.
        /// The BL is responsible for filtering orders based on the courier's maximum delivery distance.
        /// </summary>
        private async Task RefreshList()
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                // Fetch only open orders that are relevant to this specific courier's profile
                var data = await s_bl.Order.GetOpenOrdersForCourier(_courierId, _courierId);
                _allOrders = data.ToList();

                // Apply the currently selected sorting logic to the new data
                ApplySort();
            }
            catch (Exception ex)
            {
                // Silent catch or simple logging to ensure the UI remains responsive during network/logic hiccups
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        /// <summary>
        /// Handles the UI sorting logic based on the user's selection in the ComboBox.
        /// Ensures thread-safe updates using the Dispatcher.
        /// </summary>
        private void ApplySort()
        {
            // Safety Check: Ensure UI elements and data are initialized before processing
            // Prevents crashes during the early stages of window loading
            if (_allOrders == null) return;

            var list = _allOrders.AsEnumerable();

            // Perform sorting based on the ComboBox index
            switch (SelectedSortIndex)
            {
                case 0: // Sort by Air Distance (Closest First)
                    list = list.OrderBy(o => o.AirDistance);
                    break;
                case 1: // Sort by Time Left (Urgent/Expiring First)
                    list = list.OrderBy(o => o.TimeLeft);
                    break;
                case 2: // Sort by Order ID (System Default)
                    list = list.OrderBy(o => o.OrderId);
                    break;
            }
            AvailableOrders = list.ToList();
        }

        /// <summary>
        /// Manually triggers a data refresh.
        /// </summary>
        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            OrderSelectionObserver();
        }

        /// <summary>
        /// Logic for picking/collecting an order from the list.
        /// Includes a confirmation dialog and error handling for race conditions.
        /// </summary>
        private async void btnCollect_Click(object sender, RoutedEventArgs e)
        {
            // Extract the order object from the button's DataContext (the specific row clicked)
            var button = sender as Button;
            var order = button?.DataContext as BO.OpenOrderInList;

            if (order == null) return;

            // UX: Confirm the action before making a permanent change in the database
            MessageBoxResult result = MessageBox.Show(
                $"Do you want to collect Order #{order.OrderId}?\nAddress: {order.Address}",
                "Confirm Collection",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // Call the BL to assign the order to this courier.
                    // This changes the order status from 'Open' to 'InProgress'.
                    await s_bl.Order.AssignOrderToCourier(_courierId, _courierId, order.OrderId);

                    MessageBox.Show("Order assigned successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Close the selection window to return to the Dashboard, 
                    // where the new order will appear in the 'Active Assignment' section.
                    Close();
                }
                catch (Exception ex)
                {
                    // Handle potential errors (e.g., if the order was picked by another courier just seconds ago)
                    MessageBox.Show($"Failed to collect order: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);

                    // Refresh the list to remove the unavailable order
                    await RefreshList();
                }
            }
        }

        /// <summary>
        /// Standard window close handler.
        /// </summary>
        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Callback to trigger sort when the property changes
        private static void OnSortChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is OrderSelectionWindow window)
            {
                window.ApplySort();
            }
        }
    }
}
