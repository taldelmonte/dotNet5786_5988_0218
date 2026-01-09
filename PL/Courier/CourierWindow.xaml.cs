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
    /// Interaction logic for CourierWindow.xaml
    /// </summary>
    public partial class CourierWindow : Window
    {
        // Access to the Business Logic layer

        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        private readonly int requesterId = s_bl.Admin.GetConfig().AdminID;
        // Property to hold the dynamic text for the action button
        public string ActionButtonContent { get; set; }
        // 9B: Definition of a Dependency Property for the logical entity
        public BO.Courier? CurrentCourier
        {
            get { return (BO.Courier?)GetValue(CurrentCourierProperty); }
            set { SetValue(CurrentCourierProperty, value); }
        }
        public static readonly DependencyProperty CurrentCourierProperty =
            DependencyProperty.Register("CurrentCourier", typeof(BO.Courier), typeof(CourierWindow), new PropertyMetadata(null));
        public CourierWindow() : this(0) { }
        /// <summary>
        /// Constructor for the Courier Window.
        /// </summary>
        /// <param name="id">0 for Add mode, non-zero for Update mode</param>
        public CourierWindow(int id = 0)

        {
            // Set the button text before InitializeComponent based on the mode
            ActionButtonContent = (id == 0) ? "Add" : "Update";
            InitializeComponent(); // חייב להיות לפני השימוש ב-pbPassword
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
            }
            InitializeComponent();
            this.DataContext = this;
        }

        /// <summary>
        /// Event handler for the single Add/Update button.
        /// </summary>
        private void btnAction_Click(object sender, RoutedEventArgs e)

        {
            try

            {
                // === מנגנון שחזור עם הודעה (Smart Undo) ===

                if (ActionButtonContent == "Update")
                {
                    // בדיקות ספציפיות לשדות החובה
                    bool isIdEmpty = CurrentCourier.Id == 0;
                    bool isNameEmpty = string.IsNullOrWhiteSpace(CurrentCourier.Name);
                    bool isPhoneEmpty = string.IsNullOrWhiteSpace(CurrentCourier.Phone);
                    bool isPasswordEmpty = string.IsNullOrWhiteSpace(CurrentCourier.Password);

                    // בדיקה כללית אם יש מסגרות אדומות אחרות (Validation)
                    bool hasVisualErrors = !IsPageValid(this);

                    if (isIdEmpty || isNameEmpty || isPhoneEmpty || isPasswordEmpty || hasVisualErrors)
                    {
                        // 1. זיהוי הודעת השגיאה המתאימה
                        string errorMsg = "One or more fields are invalid.";

                        if (isIdEmpty)
                            errorMsg = "ID is required and cannot be 0.";
                        else if (isNameEmpty)
                            errorMsg = "Courier Name is required.";
                        else if (isPhoneEmpty)
                            errorMsg = "Phone Number is required.";
                        else if (isPasswordEmpty)
                            errorMsg = "Password is required.";

                        // הוספת הסבר שהנתונים ישוחזרו
                        errorMsg += "\n\nThe original value will be restored.";

                        // 2. הצגת ההודעה למשתמש
                        MessageBox.Show(errorMsg, "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);

                        // 3. ביצוע השחזור (טעינה מחדש מהדאטה-בייס)
                        courierObserver();

                        // 4. יציאה (לא שומרים שינויים)
                        return;
                    }
                }
                // === סוף מנגנון השחזור ===

                // Perform action based on the mode determined in the constructor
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

        // פונקציית עזר לבדוק אם יש שגיאות ויזואליות (מסגרות אדומות) בחלון
        private bool IsPageValid(DependencyObject parent)
        {
            // בדיקה אם לאלמנט הנוכחי יש שגיאה
            if (Validation.GetHasError(parent))
                return false;

            // סריקה רקורסיבית של הילדים של האלמנט
            foreach (object child in LogicalTreeHelper.GetChildren(parent))
            {
                if (child is DependencyObject depChild)
                {
                    if (!IsPageValid(depChild)) return false;
                }
            }
            return true;
        }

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
                CurrentCourier.Password = ((PasswordBox)sender).Password;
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
