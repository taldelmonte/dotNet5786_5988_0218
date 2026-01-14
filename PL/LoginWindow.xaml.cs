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

        private bool _isSyncing = false; 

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
            if (string.IsNullOrWhiteSpace(txtUserId.Text) || !int.TryParse(txtUserId.Text, out int userId))
            {
                MessageBox.Show("Please enter a valid numeric User ID.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string inputPassword = (txtVisiblePassword.Visibility == Visibility.Visible)
                                    ? txtVisiblePassword.Text
                                    : pbPassword.Password;

            // ===========================================
            // 2. Authentication Process
            // ===========================================
            try
            {
                BO.UserRole role = s_bl.Courier.Login(userId, inputPassword);

                // ===========================================
                // 3. Routing based on the returned role
                // ===========================================
                switch (role)
                {
                    case BO.UserRole.Admin:
                        new MainWindow().Show();
                        ClearFields(false); 
                        break;

                    case BO.UserRole.Courier:
                        new PL.Screens_for_couriers.CourierDashboardWindow(userId).Show();
                        ClearFields(false);
                        break;

                    default:
                        MessageBox.Show("Unknown user role.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (BO.BlAuthenticationException ex)
            {
                MessageBox.Show(ex.Message, "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                txtUserId.Focus();
                txtUserId.SelectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("System Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Resets the login form fields.
        /// </summary>
        /// <param name="setFocus">If true, sets focus back to User ID field (bringing window to front).</param>
        private void ClearFields(bool setFocus = true)
        {
            txtUserId.Clear();
            pbPassword.Clear();
            txtVisiblePassword.Clear();

            pbPassword.Visibility = Visibility.Visible;
            txtVisiblePassword.Visibility = Visibility.Collapsed;

            if (setFocus)
            {
                txtUserId.Focus();
            }
        }

        /// <summary>
        /// Toggles the visibility of the password between a standard PasswordBox 
        /// and a plain-text TextBox.
        /// </summary>
        private void btnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            if (pbPassword.Visibility == Visibility.Visible)
            {
                pbPassword.Visibility = Visibility.Collapsed;
                txtVisiblePassword.Visibility = Visibility.Visible;

                txtVisiblePassword.Focus();
                txtVisiblePassword.CaretIndex = txtVisiblePassword.Text.Length;
            }
            else
            {
                txtVisiblePassword.Visibility = Visibility.Collapsed;
                pbPassword.Visibility = Visibility.Visible;

                pbPassword.Focus();
            }
        }
        private void pbPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;

            _isSyncing = true;
            txtVisiblePassword.Text = pbPassword.Password; 
            _isSyncing = false;
        }
        private void txtVisiblePassword_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncing) return;

            _isSyncing = true;
            pbPassword.Password = txtVisiblePassword.Text; 
        }


    }
}

