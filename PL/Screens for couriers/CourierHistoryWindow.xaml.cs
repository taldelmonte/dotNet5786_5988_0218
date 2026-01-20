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

        // Stage 7: Mutex for synchronizing UI updates
        private readonly ObserverMutex _historyMutex = new();

        #region Dependency Properties (WPF Data Binding)
        // The list displayed in the DataGrid
        public IEnumerable<BO.ClosedDeliveryInList> FilteredDeliveries
        {
            get { return (IEnumerable<BO.ClosedDeliveryInList>)GetValue(FilteredDeliveriesProperty); }
            set { SetValue(FilteredDeliveriesProperty, value); }
        }
        public static readonly DependencyProperty FilteredDeliveriesProperty =
            DependencyProperty.Register("FilteredDeliveries", typeof(IEnumerable<BO.ClosedDeliveryInList>), typeof(CourierHistoryWindow));


        // Selected Filter (Status) - Replaces ComboBox Name
        public BO.DeliveryEndType? SelectedFilterStatus
        {
            get { return (BO.DeliveryEndType?)GetValue(SelectedFilterStatusProperty); }
            set { SetValue(SelectedFilterStatusProperty, value); }
        }
        public static readonly DependencyProperty SelectedFilterStatusProperty =
            DependencyProperty.Register("SelectedFilterStatus", typeof(BO.DeliveryEndType?), typeof(CourierHistoryWindow),
                new PropertyMetadata(null, OnFilterOrSortChanged)); // Trigger update automatically


        // Selected Sort Option - Replaces ComboBox Name
        public int SelectedSortIndex
        {
            get { return (int)GetValue(SelectedSortIndexProperty); }
            set { SetValue(SelectedSortIndexProperty, value); }
        }
        public static readonly DependencyProperty SelectedSortIndexProperty =
            DependencyProperty.Register("SelectedSortIndex", typeof(int), typeof(CourierHistoryWindow),
                new PropertyMetadata(0, OnFilterOrSortChanged)); // Trigger update automatically

        #endregion

        /// <summary>
        /// Constructor for the Courier History Window.
        /// </summary>
        /// <param name="courierId">The unique ID of the courier whose history is being viewed.</param>
        public CourierHistoryWindow(int courierId)
        {
            InitializeComponent();
            _courierId = courierId;

            this.Loaded += Window_Loaded;
            this.Closing += Window_Closing;
        }

        /// <summary>
        /// Observer callback method triggered by the BL.
        /// Stage 7: Implements thread-safe UI updates using ObserverMutex.
        /// </summary>
        private void HistoryObserver()
        {
            // Check if update is in progress
            if (_historyMutex.CheckAndSetLoadInProgressOrRestartRequired())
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
                    // Swallow errors
                }

                // Check for restart
                if (await _historyMutex.UnsetLoadInProgressAndCheckRestartRequested())
                {
                    HistoryObserver();
                }
            });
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
                s_bl.Courier.AddObserver(_courierId, HistoryObserver);
            }
            catch { }

            // Initial load
            HistoryObserver();
        }

        /// <summary>
        /// Cleanup logic: Unregisters the observer to prevent memory leaks.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                s_bl.Courier.RemoveObserver(_courierId, HistoryObserver);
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

                // Materialize to list immediately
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
            if (_allDeliveries == null) return;

            var list = _allDeliveries.AsEnumerable();

            // Filtering Stage
            // Filter the history based on the completion outcome (e.g., Successfully Delivered vs. Refused).
            if (SelectedFilterStatus != null)
            {
                list = list.Where(d => d.DeliveryEndType == SelectedFilterStatus);
            }

            // Sorting Stage
            // Sort based on the user's selection in the ComboBox.
            switch (SelectedSortIndex)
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
            // Update the DataGrid source to reflect filtered and sorted data.
            FilteredDeliveries = list.ToList();
        }

        /// <summary>
        /// Resets all UI filters and returns the list to the default view.
        /// </summary>
        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            SelectedFilterStatus = null;
            SelectedSortIndex = 0; // Default to Newest First
        }

        /// <summary>
        /// Closes the history window.
        /// </summary>
        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Callback wrapper to call non-static method
        private static void OnFilterOrSortChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CourierHistoryWindow window)
            {
                window.ApplyFilterAndSort();
            }
        }
    }
}
