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
            DataContext = this;
        }


        public string UserId
        {
            get { return (string)GetValue(UserIdProperty); }
            set { SetValue(UserIdProperty, value); }
        }
        public static readonly DependencyProperty UserIdProperty =
            DependencyProperty.Register("UserId", typeof(string), typeof(LoginWindow), new PropertyMetadata(""));

        public string UserPassword
        {
            get { return (string)GetValue(UserPasswordProperty); }
            set { SetValue(UserPasswordProperty, value); }
        }
        public static readonly DependencyProperty UserPasswordProperty =
            DependencyProperty.Register("UserPassword", typeof(string), typeof(LoginWindow), new PropertyMetadata(""));

        public bool IsPasswordVisible
        {
            get { return (bool)GetValue(IsPasswordVisibleProperty); }
            set { SetValue(IsPasswordVisibleProperty, value); }
        }
        public static readonly DependencyProperty IsPasswordVisibleProperty =
            DependencyProperty.Register("IsPasswordVisible", typeof(bool), typeof(LoginWindow), new PropertyMetadata(false));




        /// <summary>
        /// Event handler for the Login button. 
        /// Validates input, authenticates credentials, and routes the user to the appropriate dashboard.
        /// </summary>
        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            // ===========================================
            // 1. Input Validation
            // ===========================================
            if (string.IsNullOrWhiteSpace(UserId) || !int.TryParse(UserId, out int userId))
            {
                MessageBox.Show("Please enter a valid numeric User ID.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string inputPassword = IsPasswordVisible ? UserPassword : pbPassword.Password;
                                   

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
                        ClearFields(); 
                        break;

                    case BO.UserRole.Courier:
                        new PL.Screens_for_couriers.CourierDashboardWindow(userId).Show();
                        ClearFields();
                        break;

                    default:
                        MessageBox.Show("Unknown user role.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (BO.BlAuthenticationException ex)
            {
                MessageBox.Show(ex.Message, "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("System Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Toggles the visibility of the password between a standard PasswordBox 
        /// and a plain-text TextBox.
        /// </summary>
        private void btnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            if (!IsPasswordVisible)
            {
                UserPassword = pbPassword.Password;
            }
            else
            {
                pbPassword.Password = UserPassword;
            }

            IsPasswordVisible = !IsPasswordVisible;
        }
        private void pbPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;

            _isSyncing = true;
            UserPassword = pbPassword.Password; 
            _isSyncing = false;
        }

        /// <summary>
        /// </summary>
        private void ClearFields()
        {
            UserId = string.Empty;
            UserPassword = string.Empty;

            if (pbPassword != null)
            {
                pbPassword.Password = string.Empty;
            }
            IsPasswordVisible = false;
        }

    }
}

