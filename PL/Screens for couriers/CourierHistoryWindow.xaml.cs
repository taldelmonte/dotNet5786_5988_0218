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
    // <summary>
    /// Interaction logic for CourierHistoryWindow.xaml.
    /// Displays a comprehensive log of all completed deliveries for a specific courier.
    /// </summary>
    public partial class CourierHistoryWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        private static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        private int _courierId;

        // Local cache of all deliveries to allow fast client-side filtering/sorting 
        // without constant database requests.
        private List<BO.ClosedDeliveryInList> _allDeliveries = new();

        /// <summary>
        /// Constructor for the Courier History Window.
        /// </summary>
        /// <param name="courierId">The unique ID of the courier whose history is being viewed.</param>
        public CourierHistoryWindow(int courierId)
        {
            InitializeComponent();
            _courierId = courierId;
        }

        /// <summary>
        /// Initialization logic: Loads data and registers the window as an observer.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Register for real-time updates (Observer Pattern).
            // This ensures that if the courier completes a delivery while this window is open, 
            // the history list updates automatically.
            try
            {
                s_bl.Courier.AddObserver(_courierId, () => Dispatcher.Invoke(RefreshList));
            }
            catch { }

            RefreshList();
        }

        /// <summary>
        /// Cleanup logic: Unregisters the observer to prevent memory leaks.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                s_bl.Courier.RemoveObserver(_courierId, () => Dispatcher.Invoke(RefreshList));
            }
            catch { }
        }

        /// <summary>
        /// Fetches raw history data from the BL and updates the local cache.
        /// </summary>
        private void RefreshList()
        {
            try
            {
                // Fetch the list of closed deliveries for this specific courier.
                IEnumerable<BO.ClosedDeliveryInList> data = s_bl.Order.GetClosedDeliveries(_courierId, _courierId);
                _allDeliveries = data.ToList();

                // Re-apply current UI filters and sorting to the new data.
                ApplyFilterAndSort();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load history: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Manages client-side filtering and sorting logic.
        /// Ensures the UI stays synchronized with the user's view preferences.
        /// </summary>
        private void ApplyFilterAndSort()
        {
            // Safe Initialization check: prevents processing before UI elements are fully rendered.
            if (HistoryDataGrid == null || _allDeliveries == null) return;

            var list = _allDeliveries.AsEnumerable();

            // 1. Filtering Stage
            // Filter the history based on the completion outcome (e.g., Successfully Delivered vs. Refused).
            if (cmbFilterStatus != null && cmbFilterStatus.SelectedItem != null)
            {
                BO.DeliveryEndType selectedStatus = (BO.DeliveryEndType)cmbFilterStatus.SelectedItem;
                list = list.Where(d => d.DeliveryEndType == selectedStatus);
            }

            // 2. Sorting Stage
            // Sort based on the user's selection in the ComboBox.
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

            // Update the DataGrid source to reflect filtered and sorted data.
            HistoryDataGrid.ItemsSource = list.ToList();
        }

        /// <summary>
        /// Triggers visual updates whenever a filter or sort option is changed.
        /// </summary>
        private void FilterOrSort_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilterAndSort();
        }

        /// <summary>
        /// Resets all UI filters and returns the list to the default view.
        /// </summary>
        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            cmbFilterStatus.SelectedItem = null;
            cmbSort.SelectedIndex = 0; // Default to Newest First
        }

        /// <summary>
        /// Closes the history window.
        /// </summary>
        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
