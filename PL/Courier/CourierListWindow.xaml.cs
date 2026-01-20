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

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierListWindow.xaml.
    /// Provides an administrative interface to view, filter, and manage all couriers in the system.
    /// </summary>
    public partial class CourierListWindow : Window
    {
        // Access to the Business Logic Layer (BL) using the Factory pattern
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // The ID of the administrator making the request (retrieved from system configuration)
        private readonly int requesterId = s_bl.Admin.GetConfig().AdminID;// admin ID

        // Stage 7: Mutex for synchronizing UI updates
        private readonly ObserverMutex _listMutex = new();
        
        public BO.CourierInList? SelectedCourier { get; set; }

        
        /// <summary>
        /// Constructor for the Courier List Window.
        /// Initializes components and sets up initial data loading.
        /// </summary>
        public CourierListWindow()
        {
            InitializeComponent();

            // Set DataContext to 'this' to enable WPF data binding to properties defined in this class
            this.DataContext = this;

            // Initial load of the list using the helper method
            RefreshList();

            // Register for the Window.Loaded event in the code-behind.
            // This ensures the observer is registered only when the window is fully loaded.
            Loaded += Window_Loaded;
            Closed += Window_Closed;
        }

        #region Dependency Properties (WPF Data Binding)

        /// <summary>
        /// Dependency Property for the Courier List.
        /// Holds the collection of 'CourierInList' objects (lightweight objects) returned by the BL.
        /// This enables real-time UI updates and advanced WPF binding features.
        /// </summary>
        public IEnumerable<BO.CourierInList> CourierList
        {
            get { return (IEnumerable<BO.CourierInList>)GetValue(CourierListProperty); }
            set { SetValue(CourierListProperty, value); }
        }

        // Registering the DependencyProperty with the WPF framework.
        // This enables powerful features like Data Binding, Animation, and value inheritance.
        // Note: We specified 'typeof(IEnumerable<BO.CourierInList>)' to match the BL return type.
        public static readonly DependencyProperty CourierListProperty =
        DependencyProperty.Register("CourierList", typeof(IEnumerable<BO.CourierInList>), typeof(CourierListWindow), new PropertyMetadata(null));
        // ---  (Dependency Property) ---
        public BO.DeliveryType? SelectedDeliveryType
        {
            get { return (BO.DeliveryType?)GetValue(SelectedDeliveryTypeProperty); }
            set { SetValue(SelectedDeliveryTypeProperty, value); }
        }

        public static readonly DependencyProperty SelectedDeliveryTypeProperty =
            DependencyProperty.Register(nameof(SelectedDeliveryType), typeof(BO.DeliveryType?), typeof(CourierListWindow),
            new PropertyMetadata(null, OnFilterChanged));


        // --- (Dependency Property) ---
        public string SelectedSortOption
        {
            get { return (string)GetValue(SelectedSortOptionProperty); }
            set { SetValue(SelectedSortOptionProperty, value); }
        }

        public static readonly DependencyProperty SelectedSortOptionProperty =
            DependencyProperty.Register(nameof(SelectedSortOption), typeof(string), typeof(CourierListWindow),
            new PropertyMetadata("None", OnFilterChanged)); 
        #endregion

        
        private static void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var window = d as CourierListWindow;
            window?.RefreshList();
        }

        /// <summary>
        /// Core logic for data retrieval. Fetches all couriers from the BL, 
        /// applies UI-side filtering and sorting, and updates the bound CourierList property.
        /// </summary>
        private void RefreshList()
        {
            // 1. Data Retrieval: Fetch all couriers from the logical layer
            var tempCouriers = s_bl.Courier.GetCouriers(requesterId);

            // 1. Data Retrieval: Fetch all couriers from the logical layer
            if (SelectedDeliveryType != null)
            {
                tempCouriers = tempCouriers.Where(c => c.DeliveryType == SelectedDeliveryType);
            }

            // 3. Sorting: Reorder the list based on user preferences
            switch (SelectedSortOption)
            {
                case "Name":
                    tempCouriers = tempCouriers.OrderBy(c => c.Name);
                    break;

                case "Type":
                    // Primary sort by Vehicle Type, Secondary sort by Name    
                    tempCouriers = tempCouriers.OrderBy(c => c.DeliveryType).ThenBy(c => c.Name);
                    break;

                case "Active":
                    // Places active couriers at the top, then sorts by Name
                    tempCouriers = tempCouriers.OrderByDescending(c => c.IsActive).ThenBy(c => c.Name);
                    break;

                case "None":
                default:
                    // Keep original order (usually by ID)
                    break;
            }

            // 4. UI Update: Update the bound property to trigger DataGrid refresh
            CourierList = tempCouriers;
        }

        /// <summary>
        /// Observer callback method. Executed by the BL whenever the courier data changes globally.
        /// Uses Dispatcher to ensure UI updates occur on the main thread.
        /// </summary>
        private void CourierListObserver()
        {
            // Stage 7: Check if an update is already in progress
            if (_listMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            // Execute the update on the UI thread asynchronously
            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    // Do the actual work (Data Retrieval & UI Update)
                    RefreshList();
                }
                catch
                {
                    // Swallow exceptions during background updates to prevent crashing
                }

                // Stage 7: Check if a restart was requested while we were working
                if (await _listMutex.UnsetLoadInProgressAndCheckRestartRequested())
                {
                    CourierListObserver(); // Restart the update process
                }
            });
        }

        /// <summary>
        /// Registers this window as an observer for courier list updates upon loading.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {

            s_bl.Courier.AddObserver(CourierListObserver);
        }

        /// <summary>
        /// Unregisters the observer when the window is closed to prevent memory leaks.
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Unregister the observer so the BL stops sending updates to this closed window.
            // Note: Use 'RemoveObserver' (matches the logic of 'AddObserver').
            s_bl.Courier.RemoveObserver(CourierListObserver);
        }

        /// <summary>
        /// Opens the detailed CourierWindow when a row is double-clicked.
        /// </summary>
        private async void DataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                if (SelectedCourier == null) return;
                // Verify courier accessibility before opening window
                await s_bl.Courier.GetCourier(requesterId, SelectedCourier.Id);

                new CourierWindow(SelectedCourier.Id).Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to open courier details: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Resets all filters and sorting options to their default "Show All" state.
        /// </summary>
        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            // Reset the logic property used for filtering
            SelectedDeliveryType = null;
            SelectedSortOption = "None";

            // Refresh the list to show all couriers from the BL
           // RefreshList();
        }

        /// <summary>
        /// Opens the CourierWindow in "Add Mode" (ID = 0).
        /// </summary>
        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {

            new CourierWindow().Show();
        }

        /// <summary>
        /// Handles the deletion of a courier directly from the list row.
        /// </summary>
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            // 1. Extract the courier object from the button's DataContext
            var courierToDelete = (sender as Button)?.DataContext as BO.CourierInList;

            if (courierToDelete == null) return;

            // 2. Security confirmation: Ensure the user wants to delete
            MessageBoxResult result = MessageBox.Show(
                $"Are you sure you want to delete courier: {courierToDelete.Name} (ID: {courierToDelete.Id})?\n\n" +
                "Note: A courier can only be deleted if they have NO delivery history.",
                "Confirm Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // Call the BL Delete method
                    // The BL checks if the courier has history or active orders
                    s_bl.Courier.DeleteCourier(requesterId, courierToDelete.Id);

                    // No manual refresh needed! 
                    // The Observer pattern triggers RefreshList automatically.
                    MessageBox.Show("Courier deleted successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    // Handle logical errors (e.g., trying to delete a courier with history)
                    MessageBox.Show(ex.Message, "Deletion Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}