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

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierListWindow.xaml
    /// </summary>
    public partial class CourierListWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        private readonly int requesterId = s_bl.Admin.GetConfig().AdminID;// admin ID


        // Property bound to the ComboBox selection to filter the list. Null represents "All" (no filter).
        public BO.DeliveryType? SelectedDeliveryType { get; set; } = null;


        // Property bound to the selected item in the ListView.
        public BO.CourierInList? SelectedCourier { get; set; }

        public CourierListWindow()
        {
            InitializeComponent();

            this.DataContext = this;
            // Initial load of the list using the helper method
            RefreshList();

            // Register for the Window.Loaded event in the code-behind.
            // This ensures the observer is registered only when the window is fully loaded.
            Loaded += Window_Loaded;


            Closed += Window_Closed;
        }

        // ==========================================
        // Dependency Property for the List
        // ==========================================


        // CLR Wrapper for the DependencyProperty.
        // Holds the list of 'CourierInList' objects (lightweight objects) returned by the BL.
        // This property allows XAML to bind to the data.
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

        private void cbSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Simply call the helper method to refresh the view
            RefreshList();
        }

        // Helper method to refresh the list based on the current filter.
        // Prevents code duplication and ensures consistent logic.
        private void RefreshList()
        {
            // 1. Retrieve the full list (using the manager ID)
            var tempCouriers = s_bl.Courier.GetCouriers(325710218);

            // 2. Apply filter based on SelectedDeliveryType
            if (SelectedDeliveryType == null)
            {
                CourierList = tempCouriers;
            }
            else
            {
                CourierList = tempCouriers.Where(c => c.DeliveryType == SelectedDeliveryType);
            }
        }

        // Observer method to be called by the BL whenever the list changes.
        // Uses Dispatcher to ensure the UI update happens on the main thread.
        private void CourierListObserver()
        {
            Dispatcher.Invoke(() => RefreshList());
        }

        // Event handler for the Window.Loaded event.
        // This method registers the observer with the BL layer to listen for data changes.
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Register the 'CourierListObserver' method to be called whenever 
            // the courier list is updated in the database (Add/Update/Delete).
            // Note: Ensure the method name 'AddObserver' matches the one defined in your BL interface.
            s_bl.Courier.AddObserver(CourierListObserver);
        }

        // Event handler for the Window.Closed event.
        // This method unregisters the observer when the window is closed to prevent memory leaks.
        private void Window_Closed(object sender, EventArgs e)
        {
            // Unregister the observer so the BL stops sending updates to this closed window.
            // Note: Use 'RemoveObserver' (matches the logic of 'AddObserver').
            s_bl.Courier.RemoveObserver(CourierListObserver);
        }


        private void DataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {

            try
            {
                // בדיקה מקדימה אם ניתן לקבל את פרטי השליח
                s_bl.Courier.GetCourier(requesterId, SelectedCourier.Id);

                // אם עבר בהצלחה - נפתח את החלון
                new CourierWindow(SelectedCourier.Id).Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to open courier details: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        // This method handles the 'Show All' button click to clear filters
        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            // 1. Reset the logic property used for filtering
            SelectedDeliveryType = null;

            // 2. Explicitly clear the selection in the ComboBox UI element
            cbVehicleSelector.SelectedIndex = -1;

            // 3. Refresh the list to show all couriers from the BL
            RefreshList();
        }

        // Event handler for the "Add New Courier" button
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
                    // 3. Call the BL Delete method
                    // The BL checks if the courier has history or active orders
                    s_bl.Courier.DeleteCourier(requesterId, courierToDelete.Id);

                    // No manual refresh needed! 
                    // The Observer pattern triggers RefreshList automatically.
                    MessageBox.Show("Courier deleted successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    // 4. Handle logical errors (e.g., trying to delete a courier with history)
                    MessageBox.Show(ex.Message, "Deletion Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

    }
}
