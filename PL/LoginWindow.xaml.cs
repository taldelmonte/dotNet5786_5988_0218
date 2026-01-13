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

namespace PL
{
    /// <summary>
    /// Interaction logic for LoginWindow.xaml.
    /// Handles user authentication and navigation for both Administrators and Couriers.
    /// </summary>
    public partial class LoginWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        public LoginWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Event handler for the Login button. 
        /// Validates input, authenticates credentials, and routes the user to the appropriate dashboard.
        /// </summary>
        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            // ===========================================
            // 1. Input Validation
            // ===========================================
            // Check if User ID is provided and is a valid integer
            if (string.IsNullOrWhiteSpace(txtUserId.Text) || !int.TryParse(txtUserId.Text, out int userId))
            {
                MessageBox.Show("Please enter a valid numeric User ID.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            // Determine which password field to read from based on the visibility toggle
            string inputPassword = (txtVisiblePassword.Visibility == Visibility.Visible)
                                    ? txtVisiblePassword.Text
                                    : pbPassword.Password;
            // ===========================================
            // 2. Authentication Process
            // ===========================================
            try
            {
                // Single call to the BL layer!
                // The BL checks if it's an Admin or Courier and validates the password against the DB.
                BO.UserRole role = s_bl.Courier.Login(userId, inputPassword);

                // ===========================================
                // 3. Routing based on the returned role
                // ===========================================
                switch (role)
                {
                    case BO.UserRole.Admin:
                        // User is an Administrator -> Open the Management Dashboard                        new MainWindow().Show();
                        ClearFields();
                        break;

                    case BO.UserRole.Courier:
                        // User is a Courier -> Open the Courier Personal Dashboard
                        // Note: Using Admin ID from config for the requester context if necessary
                        BO.Courier courier = s_bl.Courier.GetCourier(s_bl.Admin.GetConfig().AdminID, userId);

                        //MessageBox.Show($"Welcome, {courier.Name}!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                        new PL.Screens_for_couriers.CourierDashboardWindow(userId).Show();

                        ClearFields();
                        break;

                    default:
                        MessageBox.Show("Unknown user role.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (BO.BlAuthenticationException ex) // Specific login error (User not found or wrong password)
            {
                // Specific error caught if credentials don't match or user doesn't exist
                MessageBox.Show(ex.Message, "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex) // General system error
            {
                // Catch-all for unexpected system errors (e.g., database connection issues)
                MessageBox.Show("System Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Resets the login form fields and UI states for the next potential login.
        /// </summary>
        private void ClearFields()
        {
            txtUserId.Clear();
            pbPassword.Clear();
            txtUserId.Focus();
            txtVisiblePassword.Clear();
            pbPassword.Visibility = Visibility.Visible;
            txtVisiblePassword.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Toggles the visibility of the password between a standard PasswordBox 
        /// and a plain-text TextBox.
        /// </summary>
        private void btnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            if (pbPassword.Visibility == Visibility.Visible)
            {
                // Switch to Visible Mode: Copy text from PasswordBox to TextBox and update visibility                txtVisiblePassword.Text = pbPassword.Password;
                pbPassword.Visibility = Visibility.Collapsed;
                txtVisiblePassword.Visibility = Visibility.Visible;
            }
            else
            {
                // Switch to Hidden Mode: Copy text back to PasswordBox and update visibility                pbPassword.Password = txtVisiblePassword.Text;
                txtVisiblePassword.Visibility = Visibility.Collapsed;
                pbPassword.Visibility = Visibility.Visible;
            }
        }
    }
}

