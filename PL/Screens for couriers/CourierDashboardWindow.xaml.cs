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
using PL.Helpers;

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
       // private readonly Action _observerAction;

        // Stage 7: Mutex for synchronizing UI updates
        private readonly ObserverMutex _dashboardMutex = new();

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

        public BO.DeliveryEndType? SelectedDeliveryEndType
        {
            get { return (BO.DeliveryEndType?)GetValue(SelectedDeliveryEndTypeProperty); }
            set { SetValue(SelectedDeliveryEndTypeProperty, value); }
        }
        public static readonly DependencyProperty SelectedDeliveryEndTypeProperty =
            DependencyProperty.Register("SelectedDeliveryEndType", typeof(BO.DeliveryEndType?), typeof(CourierDashboardWindow), new PropertyMetadata(null));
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

            this.Loaded += Window_Loaded;
            this.Closing += Window_Closing;
        }

        /// <summary>
        /// Observer callback method triggered by the BL.
        /// Stage 7: Implements thread-safe UI updates using ObserverMutex.
        /// </summary>
        private void DashboardObserver()
        {
            // Check if update is in progress
            if (_dashboardMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            // Execute on UI Thread
            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    // RefreshData is now a Task, so we can await it
                    await RefreshData();
                }
                catch
                {
                    // Swallow errors
                }

                // Check for restart
                if (await _dashboardMutex.UnsetLoadInProgressAndCheckRestartRequested())
                {
                    DashboardObserver();
                }
            });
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
                s_bl.Courier.AddObserver(_courierId, DashboardObserver);
            }
            catch { }
           
            // Initial Load (Fire and forget, but handled safely)
            _ = RefreshData();
        }

        /// <summary>
        /// Cleanup logic: removes the observer registration to prevent memory leaks.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                s_bl.Courier.RemoveObserver(_courierId, DashboardObserver);
            }
            catch { }
        }

        /// <summary>
        /// Refreshes the window data by fetching fresh objects from the Business Logic Layer.
        /// </summary>
        private async Task RefreshData()
        {
            try
            {
                // Re-load courier data from the database.
                CurrentCourier = await s_bl.Courier.GetCourier(_courierId, _courierId);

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
        private async void btnUpdateCourier_Click(object sender, RoutedEventArgs e)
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
                var oldData = await s_bl.Courier.GetCourier(_courierId, _courierId);

                if (IsOrderActive && oldData.DeliveryType != CurrentCourier.DeliveryType)
                {
                    MessageBox.Show("Cannot change vehicle type while a delivery is in progress!", "Action Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                    await RefreshData(); // Restore original value
                    return;
                }

                // Persist changes via BL
                s_bl.Courier.UpdateCourier(_courierId, CurrentCourier);

                MessageBox.Show("Details updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                
                await RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Update failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                await RefreshData();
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

            var orderWindow = new OrderSelectionWindow(_courierId);
            orderWindow.Closed += async (s, args) => await RefreshData();
            orderWindow.Show();
        }

        /// <summary>
        /// Reports the completion of the current delivery assignment.
        /// </summary>
        private async void btnFinishDelivery_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedDeliveryEndType == null)
            {
                MessageBox.Show("Please select a delivery outcome.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BO.DeliveryEndType endType = SelectedDeliveryEndType.Value;

                if (CurrentOrder != null)
                {
                    s_bl.Order.CompleteOrderDelivery(_courierId, CurrentCourier.Id, CurrentOrder.DeliveryId, endType);
                }
                else
                {
                    MessageBox.Show("No active order found.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                MessageBox.Show($"Delivery marked as {endType}.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                await RefreshData();
                SelectedDeliveryEndType = null;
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
                CurrentCourier.Password = pbPassword.Password;
            }
        }
    }
}
