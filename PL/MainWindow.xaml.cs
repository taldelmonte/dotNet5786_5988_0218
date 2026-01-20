using PL.Helpers;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PL
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Variable to hold the open Courier Window instance (Singleton logic)
        private Courier.CourierListWindow? _courierWindow = null;

        //Placeholder for Order Window 
        private Order.OrderListWindow? _orderWindow = null;

        // Stage 7: Separate mutexes for different update channels
        private readonly ObserverMutex _clockMutex = new();
        private readonly ObserverMutex _dashboardMutex = new();
        private readonly ObserverMutex _configMutex = new();

        /// <summary>
        /// Constructor: Initializes the window and subscribes to lifecycle events
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            // Subscribe to window lifecycle events
            this.Loaded += Window_Loaded;
            this.Closed += Window_Closed;
        }

        #region Dependency Properties (Data Binding)
        // These properties enable the UI to update automatically via WPF Data Binding.

        // --- System Clock ---
        public DateTime CurrentTime
        {
            get { return (DateTime)GetValue(CurrentTimeProperty); }
            set { SetValue(CurrentTimeProperty, value); }
        }
        public static readonly DependencyProperty CurrentTimeProperty =
            DependencyProperty.Register("CurrentTime", typeof(DateTime), typeof(MainWindow));

        // --- System Configuration Properties ---
        public double ConfigMaxRange
        {
            get { return (double)GetValue(ConfigMaxRangeProperty); }
            set { SetValue(ConfigMaxRangeProperty, value); }
        }
        public static readonly DependencyProperty ConfigMaxRangeProperty =
            DependencyProperty.Register("ConfigMaxRange", typeof(double), typeof(MainWindow));

        public TimeSpan ConfigMaxTime
        {
            get { return (TimeSpan)GetValue(ConfigMaxTimeProperty); }
            set { SetValue(ConfigMaxTimeProperty, value); }
        }
        public static readonly DependencyProperty ConfigMaxTimeProperty =
            DependencyProperty.Register("ConfigMaxTime", typeof(TimeSpan), typeof(MainWindow));

        public TimeSpan ConfigRiskRange
        {
            get { return (TimeSpan)GetValue(ConfigRiskRangeProperty); }
            set { SetValue(ConfigRiskRangeProperty, value); }
        }
        public static readonly DependencyProperty ConfigRiskRangeProperty =
            DependencyProperty.Register("ConfigRiskRange", typeof(TimeSpan), typeof(MainWindow));

        public TimeSpan ConfigInactivity
        {
            get { return (TimeSpan)GetValue(ConfigInactivityProperty); }
            set { SetValue(ConfigInactivityProperty, value); }
        }
        public static readonly DependencyProperty ConfigInactivityProperty =
            DependencyProperty.Register("ConfigInactivity", typeof(TimeSpan), typeof(MainWindow));

        public int ConfigAdminId
        {
            get { return (int)GetValue(ConfigAdminIdProperty); }
            set { SetValue(ConfigAdminIdProperty, value); }
        }
        public static readonly DependencyProperty ConfigAdminIdProperty =
            DependencyProperty.Register("ConfigAdminId", typeof(int), typeof(MainWindow));

        public string ConfigAddress
        {
            get { return (string)GetValue(ConfigAddressProperty); }
            set { SetValue(ConfigAddressProperty, value); }
        }
        public static readonly DependencyProperty ConfigAddressProperty =
            DependencyProperty.Register("ConfigAddress", typeof(string), typeof(MainWindow));

        // --- Average Speed Settings ---
        public double ConfigSpeedCar
        {
            get { return (double)GetValue(ConfigSpeedCarProperty); }
            set { SetValue(ConfigSpeedCarProperty, value); }
        }
        public static readonly DependencyProperty ConfigSpeedCarProperty =
            DependencyProperty.Register("ConfigSpeedCar", typeof(double), typeof(MainWindow));

        public double ConfigSpeedMotorcycle
        {
            get { return (double)GetValue(ConfigSpeedMotorcycleProperty); }
            set { SetValue(ConfigSpeedMotorcycleProperty, value); }
        }
        public static readonly DependencyProperty ConfigSpeedMotorcycleProperty =
            DependencyProperty.Register("ConfigSpeedMotorcycle", typeof(double), typeof(MainWindow));

        public double ConfigSpeedBicycle
        {
            get { return (double)GetValue(ConfigSpeedBicycleProperty); }
            set { SetValue(ConfigSpeedBicycleProperty, value); }
        }
        public static readonly DependencyProperty ConfigSpeedBicycleProperty =
            DependencyProperty.Register("ConfigSpeedBicycle", typeof(double), typeof(MainWindow));

        public double ConfigSpeedWalking
        {
            get { return (double)GetValue(ConfigSpeedWalkingProperty); }
            set { SetValue(ConfigSpeedWalkingProperty, value); }
        }
        public static readonly DependencyProperty ConfigSpeedWalkingProperty =
            DependencyProperty.Register("ConfigSpeedWalking", typeof(double), typeof(MainWindow));

        // --- Order Statistics (Counters) ---
        public int OrdersOpen
        {
            get { return (int)GetValue(OrdersOpenProperty); }
            set { SetValue(OrdersOpenProperty, value); }
        }
        public static readonly DependencyProperty OrdersOpenProperty =
            DependencyProperty.Register("OrdersOpen", typeof(int), typeof(MainWindow));

        public int OrdersInProgress
        {
            get { return (int)GetValue(OrdersInProgressProperty); }
            set { SetValue(OrdersInProgressProperty, value); }
        }
        public static readonly DependencyProperty OrdersInProgressProperty =
            DependencyProperty.Register("OrdersInProgress", typeof(int), typeof(MainWindow));

        public int OrdersDelivered
        {
            get { return (int)GetValue(OrdersDeliveredProperty); }
            set { SetValue(OrdersDeliveredProperty, value); }
        }
        public static readonly DependencyProperty OrdersDeliveredProperty =
            DependencyProperty.Register("OrdersDelivered", typeof(int), typeof(MainWindow));

        public int OrdersRefused
        {
            get { return (int)GetValue(OrdersRefusedProperty); }
            set { SetValue(OrdersRefusedProperty, value); }
        }
        public static readonly DependencyProperty OrdersRefusedProperty =
            DependencyProperty.Register("OrdersRefused", typeof(int), typeof(MainWindow));

        public int OrdersCancelled
        {
            get { return (int)GetValue(OrdersCancelledProperty); }
            set { SetValue(OrdersCancelledProperty, value); }
        }
        public static readonly DependencyProperty OrdersCancelledProperty =
            DependencyProperty.Register("OrdersCancelled", typeof(int), typeof(MainWindow));


        // --- Timeliness Statistics ---
        public int OrdersOnTime { get { return (int)GetValue(OrdersOnTimeProperty); } set { SetValue(OrdersOnTimeProperty, value); } }
        public static readonly DependencyProperty OrdersOnTimeProperty = DependencyProperty.Register("OrdersOnTime", typeof(int), typeof(MainWindow));

        public int OrdersInRisk { get { return (int)GetValue(OrdersInRiskProperty); } set { SetValue(OrdersInRiskProperty, value); } }
        public static readonly DependencyProperty OrdersInRiskProperty = DependencyProperty.Register("OrdersInRisk", typeof(int), typeof(MainWindow));

        public int OrdersLate { get { return (int)GetValue(OrdersLateProperty); } set { SetValue(OrdersLateProperty, value); } }
        public static readonly DependencyProperty OrdersLateProperty = DependencyProperty.Register("OrdersLate", typeof(int), typeof(MainWindow));

        // --- Simulator State ---
        public bool IsSimulatorRunning { get { return (bool)GetValue(IsSimulatorRunningProperty); } set { SetValue(IsSimulatorRunningProperty, value); } }
        public static readonly DependencyProperty IsSimulatorRunningProperty = DependencyProperty.Register("IsSimulatorRunning", typeof(bool), typeof(MainWindow));

        public int Interval
        {
            get { return (int)GetValue(IntervalProperty); }
            set { SetValue(IntervalProperty, value); }
        }
        public static readonly DependencyProperty IntervalProperty =
            DependencyProperty.Register("Interval", typeof(int), typeof(MainWindow), new PropertyMetadata(1));
        #endregion

        /// <summary>
        /// Event handler to prevent typing non-English characters.
        /// Allows only: English letters, Numbers, space, comma, dot, and dash.
        /// </summary>
        private void Address_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^a-zA-Z0-9 ,.-]");
            e.Handled = regex.IsMatch(e.Text);

            if (e.Handled)
            {
                MessageBox.Show("Please enter address in English only.", "Language Restriction", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Event handler to prevent PASTING non-English text safely.
        /// </summary>
        private void Address_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            try
            {
                if (e.SourceDataObject.GetDataPresent(DataFormats.Text, true))
                {
                    string text = e.SourceDataObject.GetData(DataFormats.Text) as string;
                    if (string.IsNullOrEmpty(text)) return;

                    Regex regex = new Regex("[^a-zA-Z0-9 ,.-]");
                    if (regex.IsMatch(text))
                    {
                        e.CancelCommand();
                        e.Handled = true;

                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            MessageBox.Show("Cannot paste Hebrew or special characters in the address field.",
                                            "Paste Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }));
                    }
                }
                else
                {
                    e.CancelCommand();
                }
            }
            catch
            {
                e.CancelCommand();
            }
        }

        #region Event Handlers (UI Actions)

        /// <summary>
        /// Handles clock advancement buttons based on the Tag attribute (Min, Hour, Day, etc.).
        /// </summary>
        private void btnAddTime_Click(object sender, RoutedEventArgs e)
        {
            Button btn = (Button)sender;
            string tag = btn.Tag.ToString()!; // "Min", "Hour", "Month", etc.

            switch (tag)
            {
                case "Min": s_bl.Admin.ForwardClock(BO.TimeUnit.Minute); break;
                case "Hour": s_bl.Admin.ForwardClock(BO.TimeUnit.Hour); break;
                case "Day": s_bl.Admin.ForwardClock(BO.TimeUnit.Day); break;
                case "Month": s_bl.Admin.ForwardClock(BO.TimeUnit.Month); break; // Logic for month
                case "Year": s_bl.Admin.ForwardClock(BO.TimeUnit.Year); break;
            }
        }

        /// <summary>
        /// Saves the system configuration from UI fields to the Business Logic layer.
        /// Includes validation and a "Smart Undo" mechanism for invalid inputs.
        /// </summary>
        private async void btnSaveConfig_Click(object sender, RoutedEventArgs e)
        {
            // Check for visual validation errors (Red borders) and mandatory fields        
            bool hasVisualErrors = !IsPageValid(this);
            bool isPasswordEmpty = string.IsNullOrWhiteSpace(pbAdminPass.Password);

            if (hasVisualErrors || isPasswordEmpty)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("One or more mandatory fields are empty or invalid.");

                if (isPasswordEmpty)
                {
                    sb.AppendLine("- Password is required.");
                }

                if (hasVisualErrors)
                {
                    sb.AppendLine("- All numeric fields (ID, Distances, Speeds, Time Ranges) must be valid.");
                }

                sb.AppendLine().Append("The original configuration values will be restored.");

                MessageBox.Show(sb.ToString(), "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);

                // Clear current bindings to force a clean refresh from the DB
                ClearValue(ConfigMaxRangeProperty);
                ClearValue(ConfigMaxTimeProperty);
                ClearValue(ConfigRiskRangeProperty);
                ClearValue(ConfigInactivityProperty);
                ClearValue(ConfigAdminIdProperty);
                ClearValue(ConfigAddressProperty);
                ClearValue(ConfigSpeedCarProperty);
                ClearValue(ConfigSpeedMotorcycleProperty);
                ClearValue(ConfigSpeedBicycleProperty);
                ClearValue(ConfigSpeedWalkingProperty);

                // Restore data from the database
                configObserver();

                return;
            }
            try
            {
                // Fetch the current config to preserve internal metadata (like coordinates)
                BO.Config currentConfig = s_bl.Admin.GetConfig();

                if (currentConfig == null)
                    throw new Exception("Failed to load current configuration.");

                // Update Admin Password only if provided
                if (!string.IsNullOrWhiteSpace(pbAdminPass.Password))
                {
                    currentConfig.AdminPassword = pbAdminPass.Password;
                }


                // Update Configuration Object from UI Fields
                // Map UI properties to the logical Config object

                currentConfig.FullAddress = ConfigAddress;
                currentConfig.MaxRange = ConfigMaxRange;

                // Speed Settings
                currentConfig.AverageSpeedCar = ConfigSpeedCar;
                currentConfig.AverageSpeedMotorcycle = ConfigSpeedMotorcycle;
                currentConfig.AverageSpeedBicycle = ConfigSpeedBicycle;
                currentConfig.AverageSpeedWalking = ConfigSpeedWalking;

                // Time and Range Limits
                currentConfig.MaxDeliveryTime = ConfigMaxTime;
                currentConfig.RiskRange = ConfigRiskRange;
                currentConfig.InactivityRange = ConfigInactivity;

                // Admin ID
                currentConfig.AdminID = ConfigAdminId;

                // Save changes to Business Logic
                // The BL will automatically recalculate coordinates if the address changed.
                await s_bl.Admin.SetConfig(currentConfig);

                MessageBox.Show("Configuration updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                // Refresh the UI to ensure synchronization
                configObserver();// Sync UI with the final processed object
            }
            catch (Exception ex)
            {
                // Handle errors (e.g., Invalid values, BL validation errors)
                MessageBox.Show("Error updating config: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Handles dashboard counter clicks to open a pre-filtered list of orders.
        /// </summary>
        private void btnOpenOrders_Click(object sender, RoutedEventArgs e)
        {
            // Close existing order window to maintain Singleton rule
            if (_orderWindow != null)
            {
                _orderWindow.Close();
                _orderWindow = null;
            }

            string tag = ((Button)sender).Tag.ToString()!;

            BO.OrderInListSortBy? filterField = null;
            object? filterValue = null;

            // Attempt to parse filter as either OrderStatus or ScheduleStatus
            if (Enum.TryParse(tag, out BO.OrderStatus status))
            {
                filterField = BO.OrderInListSortBy.Status;
                filterValue = status;
            }
            else if (Enum.TryParse(tag, out BO.ScheduleStatus schedule))
            {
                filterField = BO.OrderInListSortBy.ScheduleStatus;
                filterValue = schedule;
            }

            // Open new filtered window
            _orderWindow = new Order.OrderListWindow(filterField, filterValue);

            _orderWindow.Closed += (s, args) => _orderWindow = null;

            _orderWindow.Show();
        }

        #endregion

        #region Observers (Automatic Real-Time Updates)
        /// <summary>
        /// Updates the clock property when time changes.
        /// Using Mutex to handle rapid updates from Simulator.
        /// </summary>
        private void clockObserver()
        {
            if (_clockMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    CurrentTime = s_bl.Admin.GetClock();
                }
                catch { }

                if (await _clockMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    clockObserver();
            });
        }

        /// <summary>
        /// Recalculates dashboard statistics when any order is updated in the system.
        /// </summary>
        private void dashboardObserver()
        {
            if (_dashboardMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    // Fetch all orders - Consider if you can optimize this later
                    var allOrders = s_bl.Order.GetOrders(s_bl.Admin.GetConfig().AdminID);

                    // Count orders by status and ScheduleStatus
                    OrdersOpen = allOrders.Count(o => o.Status == BO.OrderStatus.Open);
                    OrdersInProgress = allOrders.Count(o => o.Status == BO.OrderStatus.InProgress);
                    OrdersDelivered = allOrders.Count(o => o.Status == BO.OrderStatus.Delivered);
                    OrdersRefused = allOrders.Count(o => o.Status == BO.OrderStatus.Refused);
                    OrdersCancelled = allOrders.Count(o => o.Status == BO.OrderStatus.Cancelled);

                    OrdersOnTime = allOrders.Count(o => o.ScheduleStatus == BO.ScheduleStatus.OnTime);
                    OrdersInRisk = allOrders.Count(o => o.ScheduleStatus == BO.ScheduleStatus.InRisk);
                    OrdersLate = allOrders.Count(o => o.ScheduleStatus == BO.ScheduleStatus.Late);
                }
                catch { }

                if (await _dashboardMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    dashboardObserver();
            });
        }

        /// <summary>
        /// Recursively checks the UI tree for visual validation errors (Red borders).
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

        /// <summary>
        /// Updates configuration fields when config changes.
        /// </summary>
        private void configObserver()
        {
            if (_configMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    var config = s_bl.Admin.GetConfig();
                    if (config != null)
                    {
                        if (config.MaxRange != null) ConfigMaxRange = (double)config.MaxRange;
                        ConfigMaxTime = config.MaxDeliveryTime;
                        ConfigRiskRange = config.RiskRange;
                        ConfigInactivity = config.InactivityRange;
                        ConfigAdminId = config.AdminID;
                        ConfigAddress = config.FullAddress ?? "";
                        ConfigSpeedCar = (double)config.AverageSpeedCar;
                        ConfigSpeedMotorcycle = (double)config.AverageSpeedMotorcycle;
                        ConfigSpeedBicycle = (double)config.AverageSpeedBicycle;
                        ConfigSpeedWalking = (double)config.AverageSpeedWalking;
                        pbAdminPass.Password = config.AdminPassword;
                    }
                }
                catch { }

                if (await _configMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    configObserver();
            });
        }

        #endregion

        #region Window Management

        /// <summary>
        /// Initialization logic: Load initial data and register observers.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Initial data load
            clockObserver();
            configObserver();
            dashboardObserver();

            // Register observers
            s_bl.Admin.AddClockObserver(clockObserver);
            s_bl.Admin.AddConfigObserver(configObserver);

            // Register for Order changes (Crucial for live Dashboard)
            s_bl.Order.AddObserver(dashboardObserver);
        }

        /// <summary>
        /// Cleanup logic: Unregister observers and close child windows to prevent memory leaks.
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Unregister observers to prevent memory leaks
            s_bl.Admin.RemoveClockObserver(clockObserver);
            s_bl.Admin.RemoveConfigObserver(configObserver);
            s_bl.Order.RemoveObserver(dashboardObserver);

            // Stop Simulator if running
            try
            {
                s_bl.Admin.StopSimulator();
            }
            catch { }

            // Close all other child windows
            CloseOtherWindows();
        }

        /// <summary>
        /// Opens Courier Management Window (Singleton logic).
        /// </summary>
        private void btnShowCouriers_Click(object sender, RoutedEventArgs e)
        {
            if (_courierWindow == null)
            {
                _courierWindow = new Courier.CourierListWindow();
                // When closed, reset variable to null so it can be reopened
                _courierWindow.Closed += (s, args) => _courierWindow = null;
                _courierWindow.Show();
            }
            else
            {
                // If already open, bring to front
                _courierWindow.Focus();
                if (_courierWindow.WindowState == WindowState.Minimized)
                    _courierWindow.WindowState = WindowState.Normal;
            }
        }

        /// <summary>
        /// Opens Order Management Window.
        /// </summary>
        private void btnShowOrders_Click(object sender, RoutedEventArgs e)
        {
            if (_orderWindow == null)
            {
                _orderWindow = new Order.OrderListWindow();

                _orderWindow.Closed += (s, args) => _orderWindow = null;
                _orderWindow.Show();
            }
            else
            {
                _orderWindow.Focus();

                if (_orderWindow.WindowState == WindowState.Minimized)
                    _orderWindow.WindowState = WindowState.Normal;
            }
        }

        #endregion

        #region DB Maintenance

        /// <summary>
        /// Helper to close child windows before DB operations.
        /// </summary>
        private void CloseOtherWindows()
        {
            List<Window> windowsToClose = new List<Window>();
            foreach (Window w in Application.Current.Windows)
            {
                if (w != this) windowsToClose.Add(w);
            }
            foreach (Window w in windowsToClose) w.Close();
        }

        /// <summary>
        /// Triggers Database initialization with mock data.
        /// </summary>
        private void btnInitDB_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to initialize the database? (Mock data will be loaded)", "Initialize DB",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                CloseOtherWindows();
                Mouse.OverrideCursor = Cursors.Wait;
                try
                {
                    s_bl.Admin.InitializeDB();
                    // Observers will auto-refresh the UI
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Initialization Error: " + ex.Message);
                }
                finally { Mouse.OverrideCursor = null; }
            }
        }

        /// <summary>
        /// Triggers full database reset (Deletes all data).
        /// </summary>
        private void btnResetDB_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("WARNING: This will delete ALL data!", "Reset Database",
                MessageBoxButton.YesNo, MessageBoxImage.Stop) == MessageBoxResult.Yes)
            {
                CloseOtherWindows();
                Mouse.OverrideCursor = Cursors.Wait;
                try
                {
                    s_bl.Admin.ResetDB();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Reset Error: " + ex.Message);
                }
                finally { Mouse.OverrideCursor = null; }
            }
        }
        #endregion
        #region Simulator (Stage 7)

        /// <summary>
        /// Toggles the simulator state (Start/Stop) based on the current flag.
        /// </summary>
        private void btnToggleSimulator_Click(object sender, RoutedEventArgs e)
        {
            if (IsSimulatorRunning)
            {
                try
                {
                    s_bl.Admin.StopSimulator();
                    IsSimulatorRunning = false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error stopping simulator: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                if (Interval <= 0)
                {
                    MessageBox.Show("Please enter a positive speed value.", "Invalid Speed", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                try
                {
                    s_bl.Admin.StartSimulator(Interval);
                    IsSimulatorRunning = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error starting simulator: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        #endregion
    }
}

