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
    /// Interaction logic for CourierWindow.xaml.
    /// This window serves a dual purpose: adding a new courier or managing/updating an existing one.
    /// </summary>
    public partial class CourierWindow : Window
    {
        // Access to the Business Logic layer via the Factory pattern
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Administrator ID used for authorization context in logical operations
        private readonly int requesterId = s_bl.Admin.GetConfig().AdminID;


        #region Dependency Properties (WPF Data Binding)

        /// <summary>
        /// Dependency Property for the Courier entity.
        /// Binding to this property allows the UI to automatically reflect changes in the data model.
        /// </summary>
        public BO.Courier? CurrentCourier
        {
            get { return (BO.Courier?)GetValue(CurrentCourierProperty); }
            set { SetValue(CurrentCourierProperty, value); }
        }
        public static readonly DependencyProperty CurrentCourierProperty =
            DependencyProperty.Register("CurrentCourier", typeof(BO.Courier), typeof(CourierWindow), new PropertyMetadata(null));


        public string ActionButtonContent
        {
            get { return (string)GetValue(ActionButtonContentProperty); }
            set { SetValue(ActionButtonContentProperty, value); }
        }
        public static readonly DependencyProperty ActionButtonContentProperty =
            DependencyProperty.Register("ActionButtonContent", typeof(string), typeof(CourierWindow), new PropertyMetadata("Add"));
        #endregion

        // Default constructor redirects to Add Mode
        public CourierWindow() : this(0) { }


        /// <summary>
        /// Constructor for the Courier Window.
        /// </summary>
        /// <param name="id">0 for Add mode, non-zero for Update mode</param>
        public CourierWindow(int id = 0)

        {
            // 1. Determine Window Mode (Add vs Update)
            ActionButtonContent = (id == 0) ? "Add" : "Update";
            this.Loaded += Window_Loaded;
            this.Closing += Window_Closing;

            // 2. Initial Setup
            InitializeComponent();

            try
            {
                // Initialize the courier object based on the mode
                if (id == 0)
                {
                    // Add mode: Create a new empty courier object
                    CurrentCourier = new BO.Courier();
                }
                else
                {
                    // Update mode: Load existing courier details from the BL layer
                    CurrentCourier = s_bl.Courier.GetCourier(requesterId, id);
                    // Sync the PasswordBox: Since PasswordBox doesn't support binding for security, 
                    // we manually set its initial value.
                    if (!string.IsNullOrEmpty(CurrentCourier.Password))
                    {
                        pbPassword.Password = CurrentCourier.Password;
                    }
                }
            }

            catch (Exception ex)
            {
                // If loading fails, show error and close the window
                MessageBox.Show($"Error: {ex.Message}", "Loading Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
                return;
            }
            //InitializeComponent();
            this.DataContext = this;
        }

        /// <summary>
        /// Event handler for the single Add/Update button.
        /// </summary>
        private void btnAction_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Validation & Smart Undo Mechanism
                if (ActionButtonContent == "Update")
                {
                    // Check for mandatory fields
                    bool isIdEmpty = CurrentCourier.Id == 0;
                    bool isNameEmpty = string.IsNullOrWhiteSpace(CurrentCourier.Name);
                    bool isPhoneEmpty = string.IsNullOrWhiteSpace(CurrentCourier.Phone);
                    bool isPasswordEmpty = string.IsNullOrWhiteSpace(CurrentCourier.Password);

                    // Check for visual validation errors (Red borders triggered by IDataErrorInfo/Exceptions)
                    bool hasVisualErrors = !IsPageValid(this);

                    if (isIdEmpty || isNameEmpty || isPhoneEmpty || isPasswordEmpty || hasVisualErrors)
                    {

                        string errorMsg = "One or more fields are invalid.";

                        if (isIdEmpty)
                            errorMsg = "ID is required and cannot be 0.";
                        else if (isNameEmpty)
                            errorMsg = "Courier Name is required.";
                        else if (isPhoneEmpty)
                            errorMsg = "Phone Number is required.";
                        else if (isPasswordEmpty)
                            errorMsg = "Password is required.";


                        errorMsg += "\n\nThe original value will be restored.";


                        MessageBox.Show(errorMsg, "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);

                        // Trigger "Smart Undo": Re-fetch original data from the DB to clear invalid user changes
                        courierObserver();
                        return;
                    }
                }
                // 2. Logical Execution
                if (ActionButtonContent == "Add")

                {
                    // Add Mode: Call the BL Create function
                    s_bl.Courier.AddCourier(requesterId, CurrentCourier);
                    MessageBox.Show("Courier added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                else
                {
                    // Update Mode: Call the BL Update function
                    s_bl.Courier.UpdateCourier(requesterId, CurrentCourier);
                    MessageBox.Show("Courier updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                // Close the window and return to the list after a successful operation
                this.Close();
            }
            catch (Exception ex)
            {
                // Catch any BL logic errors (e.g., duplicate ID or validation errors)
                MessageBox.Show(ex.Message, "Operation Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

        }

        /// <summary>
        /// Helper: Recursively scans the visual tree to check for validation errors.
        /// </summary>
        private bool IsPageValid(DependencyObject parent)
        {
            if (Validation.GetHasError(parent))
                return false;

            foreach (object child in LogicalTreeHelper.GetChildren(parent))
            {
                if (child is DependencyObject depChild)
                {
                    if (!IsPageValid(depChild)) return false;
                }
            }
            return true;
        }

        // Observer Logic (Real-Time Synchronization)

        /// <summary>
        /// Observer method that refreshes the item from the logic layer.
        /// This method is called whenever the BL notifies about a change in this specific courier.
        /// </summary>
        private void courierObserver()
        {
            // Use Dispatcher to ensure the UI update happens on the main thread
            Dispatcher.Invoke(() =>
            {
                //  Reload the item to ensure data consistency
                int id = CurrentCourier!.Id;
                CurrentCourier = null;        // Reset the current object to trigger UI refresh
                // Fetch the updated details from the Business Logic layer
                CurrentCourier = s_bl.Courier.GetCourier(requesterId, id);
                if (CurrentCourier != null && pbPassword.Password != CurrentCourier.Password)
                {
                    pbPassword.Password = CurrentCourier.Password;
                }
            });
        }

        /// <summary>
        /// Event handler triggered when the window is loaded.
        /// Registers this window as an observer if we are in Update mode.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Only add observer if the courier already exists (ID != 0)
            if (CurrentCourier?.Id != 0)
            {
                // Register the observer method in the BL for this specific ID
                s_bl.Courier.AddObserver(CurrentCourier!.Id, courierObserver);
            }
        }

        /// <summary>
        /// 9d:e - Event handler triggered when the window is closing.
        /// Unregisters the observer to prevent memory leaks.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // 9d:e - Remove the observer before the window is destroyed
            if (CurrentCourier?.Id != 0)
            {
                s_bl.Courier.RemoveObserver(CurrentCourier!.Id, courierObserver);
            }
        }

        /// <summary>
        /// Handles the PasswordChanged event for the PasswordBox.
        /// Updates the logical entity (BO) in real-time when the user types a new password.
        /// </summary>
        private void pbPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Ensure the object exists before trying to update it
            if (CurrentCourier != null)
            {
                // Update the 'Password' property of the current courier object
                // with the plain text currently inside the PasswordBox.
                CurrentCourier.Password = pbPassword.Password;
            }
        }

        /// <summary>
        /// Handles the deletion of the courier.
        /// Performs a confirmation with the user and then calls the Business Logic (BL) layer.
        /// </summary>
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            // 1. Ask the user for confirmation before deleting
            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to delete this courier?\nThis action cannot be undone.",
                "Confirm Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            // 2. If the user confirms, proceed with deletion
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // Check that there is a selected courier
                    if (CurrentCourier != null)
                    {
                        // Call the BL to delete the courier.
                        // The BL will throw an exception if the courier has delivery history
                        // or is currently handling any active deliveries
                        s_bl.Courier.DeleteCourier(requesterId, CurrentCourier.Id);
                        // Inform the user that the courier was successfully deleted
                        MessageBox.Show("Courier deleted successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        // Close the current window after deletion
                        this.Close();
                    }
                }
                catch (Exception ex)
                {
                    // Handle errors from the BL (e.g., courier cannot be deleted due to delivery history)
                    MessageBox.Show($"Deletion Failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}