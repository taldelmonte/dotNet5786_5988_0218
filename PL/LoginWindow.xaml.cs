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
    /// Interaction logic for LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        public LoginWindow()
        {
            InitializeComponent();
        }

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
            string inputPassword = pbPassword.Password;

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
                        // Identified as Admin -> Open Admin Dashboard
                        new MainWindow().Show();
                        ClearFields();
                        break;

                    case BO.UserRole.Courier:
                        // Identified as Courier -> Fetch details to check activity status and welcome user
                        // We use GetConfig().AdminID because the requester for system lookups is the Admin
                        BO.Courier courier = s_bl.Courier.GetCourier(s_bl.Admin.GetConfig().AdminID, userId);

                        if (!courier.IsActive)
                        {
                            MessageBox.Show("Account is inactive. Contact admin.", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Stop);
                            return;
                        }

                        MessageBox.Show($"Welcome, {courier.Name}!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                        // TODO: Open Courier Window
                        // new CourierActionWindow(userId).Show();

                        ClearFields();
                        break;

                    default:
                        MessageBox.Show("Unknown user role.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (BO.BlAuthenticationException ex) // Specific login error (User not found or wrong password)
            {
                MessageBox.Show(ex.Message, "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex) // General system error
            {
                MessageBox.Show("System Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Helper method to clear input fields and reset focus.
        /// </summary>
        private void ClearFields()
        {
            txtUserId.Clear();
            pbPassword.Clear();
            txtUserId.Focus();
        }
    }
}

