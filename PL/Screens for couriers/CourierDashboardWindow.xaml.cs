using BlApi;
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
    /// <summary>
    /// Interaction logic for CourierDashboardWindow.xaml.
    /// Acts as the main interface for a logged-in courier to manage their profile 
    /// and view their current active delivery assignment.
    /// </summary>
    public partial class CourierDashboardWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        
        private int _courierId;
        private double? _maxCompanyDistance;

        #region Dependency Properties (WPF Data Binding)

        /// <summary>
        /// Dependency Property for the currently logged-in courier entity.
        /// Enables automatic UI updates when the courier data changes.
        /// </summary>
        public BO.Courier CurrentCourier
        {
            get { return (BO.Courier)GetValue(CurrentCourierProperty); }
            set { SetValue(CurrentCourierProperty, value); }
        }
        public static readonly DependencyProperty CurrentCourierProperty =
            DependencyProperty.Register("CurrentCourier", typeof(BO.Courier), typeof(CourierDashboardWindow));

        /// <summary>
        /// Dependency Property representing the order currently being handled by the courier.
        /// </summary>
        public BO.OrderInProgress? CurrentOrder
        {
            get { return (BO.OrderInProgress?)GetValue(CurrentOrderProperty); }
            set { SetValue(CurrentOrderProperty, value); }
        }
        public static readonly DependencyProperty CurrentOrderProperty =
            DependencyProperty.Register("CurrentOrder", typeof(BO.OrderInProgress), typeof(CourierDashboardWindow));

        /// <summary>
        /// Dependency Property to track if the courier has an active assignment.
        /// Used in XAML to toggle visibility and enable/disable UI elements.
        /// </summary>
        public bool IsOrderActive
        {
            get { return (bool)GetValue(IsOrderActiveProperty); }
            set { SetValue(IsOrderActiveProperty, value); }
        }
        public static readonly DependencyProperty IsOrderActiveProperty =
            DependencyProperty.Register("IsOrderActive", typeof(bool), typeof(CourierDashboardWindow));

        #endregion


        // Visual helper properties for status display
        public string StatusText => CurrentCourier?.IsActive == true ? "Active" : "Inactive";
        public Brush StatusColor => CurrentCourier?.IsActive == true ? Brushes.Green : Brushes.Red;

        /// <summary>
        /// Constructor for the Courier Dashboard.
        /// </summary>
        /// <param name="courierId">The ID of the authenticated courier.</param>
        public CourierDashboardWindow(int courierId)
        {
            InitializeComponent();
            _courierId = courierId;
            _maxCompanyDistance = s_bl.Admin.GetConfig().MaxRange;
        }

        /// <summary>
        /// Initialization logic: registers the window as an observer and loads initial data.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Register for real-time updates (Stage 5 Observer Pattern).
            // Whenever the BL notifies a change for this courier, the UI will refresh automatically.
            try
            {
                s_bl.Courier.AddObserver(_courierId, () => Dispatcher.Invoke(RefreshData));
            }
            catch { }

            RefreshData();
        }

        /// <summary>
        /// Cleanup logic: removes the observer registration to prevent memory leaks.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                s_bl.Courier.RemoveObserver(_courierId, () => Dispatcher.Invoke(RefreshData));
            }
            catch { }
        }

        /// <summary>
        /// Refreshes the window data by fetching fresh objects from the Business Logic Layer.
        /// </summary>
        private void RefreshData()
        {
            try
            {
                // Re-load courier data from the database.
                CurrentCourier = s_bl.Courier.GetCourier(_courierId, _courierId);

                // Manual sync for PasswordBox: Since PasswordBox doesn't support two-way binding, 
                // we manually update it when the underlying model changes.
                if (CurrentCourier != null && !string.IsNullOrEmpty(CurrentCourier.Password))
                {
                   
                    if (pbPassword.Password != CurrentCourier.Password)
                    {
                        pbPassword.Password = CurrentCourier.Password;
                    }
                }

                // Update active assignment status
                CurrentOrder = CurrentCourier.CurrentOrder;
                IsOrderActive = (CurrentOrder != null);

               
            }
            catch (Exception ex)
            {
                // If data cannot be loaded (e.g., courier deleted), inform the user and exit.
                MessageBox.Show($"Error loading data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        /// <summary>
        /// Validates business rules and updates the courier's profile in the database.
        /// </summary>
        private void btnUpdateCourier_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Business Rule 1: Max distance validation against company policy.
                if (CurrentCourier.MaxDistance == null || CurrentCourier.MaxDistance > _maxCompanyDistance)
                {
                    MessageBox.Show($"Max distance cannot exceed company limit ({_maxCompanyDistance} km).", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Business Rule 2: Prevent changing vehicle type while a delivery is in progress.
                var oldData = s_bl.Courier.GetCourier(_courierId, _courierId);

                if (IsOrderActive && oldData.DeliveryType != CurrentCourier.DeliveryType)
                {
                    MessageBox.Show("Cannot change vehicle type while a delivery is in progress!", "Action Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                    RefreshData(); // Restore original value
                    return;
                }

                // Persist changes via BL
                s_bl.Courier.UpdateCourier(_courierId, CurrentCourier);

                MessageBox.Show("Details updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                
                RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Update failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                RefreshData();
            }
        }

        /// <summary>
        /// Opens the order selection dialog. Only available for active couriers.
        /// </summary>
        private void btnPickOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!CurrentCourier.IsActive)
            {
                MessageBox.Show("Inactive couriers cannot pick orders.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            new OrderSelectionWindow(_courierId).ShowDialog();

            // Refresh dashboard after the selection window closes
            RefreshData();
        }

        /// <summary>
        /// Reports the completion of the current delivery assignment.
        /// </summary>
        private void btnFinishDelivery_Click(object sender, RoutedEventArgs e)
        {
            if (cmbEndStatus.SelectedItem == null)
            {
                MessageBox.Show("Please select a delivery outcome.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BO.DeliveryEndType endType = (BO.DeliveryEndType)cmbEndStatus.SelectedItem;

                // כאן תבוא הקריאה לפונקציה בשכבת ה-BL שמסיימת משלוח (למשל בממשק IDelivery או ICourier)
                // מכיוון ש-CourierImplementation ששלחת לא מכיל פונקציה כזו, השארתי את זה כהערה.
                // bl.Delivery.CompleteDelivery(_courierId, CurrentOrder.Id, endType);

                MessageBox.Show($"Delivery marked as {endType}. (Logic not implemented in supplied BL snippet)", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                RefreshData();
                cmbEndStatus.SelectedItem = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Opens the courier's personal delivery history window.
        /// </summary>
        private void btnHistory_Click(object sender, RoutedEventArgs e)
        {
            new CourierHistoryWindow(_courierId).Show();
        }

        /// <summary>
        /// Syncs the PasswordBox content with the logical entity on every keystroke.
        /// </summary>
        private void pbPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (CurrentCourier != null)
            {
                // מעדכן את האובייקט הלוגי בכל פעם שיש שינוי בתיבה
                CurrentCourier.Password = pbPassword.Password;
            }
        }
    }
}
