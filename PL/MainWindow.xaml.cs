using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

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

        // --- System Clock ---
        public DateTime CurrentTime
        {
            get { return (DateTime)GetValue(CurrentTimeProperty); }
            set { SetValue(CurrentTimeProperty, value); }
        }
        public static readonly DependencyProperty CurrentTimeProperty =
            DependencyProperty.Register("CurrentTime", typeof(DateTime), typeof(MainWindow));

        // --- Configuration Properties (Matching the XAML TextBoxes) ---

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

        public int OrdersOnTime { get { return (int)GetValue(OrdersOnTimeProperty); } set { SetValue(OrdersOnTimeProperty, value); } }
        public static readonly DependencyProperty OrdersOnTimeProperty = DependencyProperty.Register("OrdersOnTime", typeof(int), typeof(MainWindow));

        public int OrdersInRisk { get { return (int)GetValue(OrdersInRiskProperty); } set { SetValue(OrdersInRiskProperty, value); } }
        public static readonly DependencyProperty OrdersInRiskProperty = DependencyProperty.Register("OrdersInRisk", typeof(int), typeof(MainWindow));

        public int OrdersLate { get { return (int)GetValue(OrdersLateProperty); } set { SetValue(OrdersLateProperty, value); } }

        public static readonly DependencyProperty OrdersLateProperty = DependencyProperty.Register("OrdersLate", typeof(int), typeof(MainWindow));
        public static readonly DependencyProperty OrdersCancelledProperty =
            DependencyProperty.Register("OrdersCancelled", typeof(int), typeof(MainWindow));
        #endregion

        #region Event Handlers (UI Actions)

        // --- Clock Advancement Buttons ---
        // Using a single handler for all clock buttons (based on Tag)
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
            // Note: The Observer will automatically update the UI and Dashboard
        }

        // --- Configuration Update Button ---
        private void btnSaveConfig_Click(object sender, RoutedEventArgs e)
        {
            // 1. בדיקה אם יש "מסגרות אדומות" (למשל מחקו מספר בשדה מספרי)
            // 2. בדיקה ידנית אם הכתובת ריקה (כי מחרוזת ריקה לא תמיד נחשבת שגיאה ב-Binding)
            bool hasVisualErrors = !IsPageValid(this);
            bool isPasswordEmpty = string.IsNullOrWhiteSpace(pbAdminPass.Password);

            // אם יש בעיה במספרים או בסיסמא (אבל מתעלמים מהכתובת)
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

                // הודעת השחזור
                sb.AppendLine().Append("The original configuration values will be restored.");

                // הצגת ההודעה
                MessageBox.Show(sb.ToString(), "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);

                // --- שחזור הנתונים ---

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

                // עכשיו כשהערכים "נקיים", הקריאה הזו תכניס את הערכים מהדאטה-בייס
                // והמסך יתעדכן בוודאות!
                configObserver();

                return; // יוצאים מהפונקציה מיד
            }
                try
            {
                // 1. Retrieve existing configuration from BL
                // We fetch the current object first to ensure we don't lose internal data 
                // (like Latitude/Longitude) that might not be displayed on the screen.
                BO.Config currentConfig = s_bl.Admin.GetConfig();

                if (currentConfig == null)
                    throw new Exception("Failed to load current configuration.");

                // 2. Handle Admin Password
                // Only update the password if the user actually typed something new.
                // If the box is empty, we keep the old password.
                if (!string.IsNullOrWhiteSpace(pbAdminPass.Password))
                {
                    currentConfig.AdminPassword = pbAdminPass.Password;
                }

                
                // 3. Update Configuration Object from UI Fields

                // General Information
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

                // 4. Save changes to Business Logic
                // The BL will automatically recalculate coordinates if the address changed.
                s_bl.Admin.SetConfig(currentConfig);

                MessageBox.Show("Configuration updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                // 5. Refresh the UI to ensure synchronization
                configObserver();
            }
            catch (Exception ex)
            {
                // Handle errors (e.g., Invalid values, BL validation errors)
                MessageBox.Show("Error updating config: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- Dashboard Button Clicks (Filter Orders) ---
        private void btnOpenOrders_Click(object sender, RoutedEventArgs e)
        {// 1. סגירת חלון הזמנות קודם אם קיים (לפי הדרישה למסך יחיד)
            if (_orderWindow != null)
            {
                _orderWindow.Close();
                _orderWindow = null;
            }

            // 2. זיהוי על איזה כפתור לחצו (לפי ה-Tag ב-XAML)
            string tag = ((Button)sender).Tag.ToString()!;

            BO.OrderInListSortBy? filterField = null;
            object? filterValue = null;

            // 3. ניסיון להמיר ל-OrderStatus (עבור: Open, Delivered, etc.)
            if (Enum.TryParse(tag, out BO.OrderStatus status))
            {
                filterField = BO.OrderInListSortBy.Status;
                filterValue = status;
            }
            // 4. ניסיון להמיר ל-ScheduleStatus (עבור: Late, OnTime, InRisk)
            else if (Enum.TryParse(tag, out BO.ScheduleStatus schedule))
            {
                filterField = BO.OrderInListSortBy.ScheduleStatus;
                filterValue = schedule;
            }

            // 5. פתיחת החלון החדש עם הפרמטרים שגילינו
            _orderWindow = new Order.OrderListWindow(filterField, filterValue);

            // איפוס המשתנה כשהחלון נסגר
            _orderWindow.Closed += (s, args) => _orderWindow = null;

            _orderWindow.Show();
        }

        #endregion

        #region Observers (Automatic Updates)

        /// <summary>
        /// Updates the clock property when time changes.
        /// </summary>
        private void clockObserver()
        {
            Dispatcher.Invoke(() =>
            {
                CurrentTime = s_bl.Admin.GetClock();
            });
        }

        /// <summary>
        /// Updates dashboard statistics when orders change.
        /// </summary>
        private void dashboardObserver()
        {
            Dispatcher.Invoke(() =>
            {
                // Fetch all orders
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


            });
        }

        // פונקציית עזר לבדוק אם יש שגיאות ויזואליות (מסגרות אדומות) בחלון
        private bool IsPageValid(DependencyObject parent)
        {
            // בדיקה אם לאלמנט הנוכחי יש שגיאה
            if (Validation.GetHasError(parent))
                return false;

            // סריקה רבורסיבית של הילדים של האלמנט (כי הטקסט-בוקסים נמצאים בתוך גריד, בתוך גרופ-בוקס וכו')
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
            Dispatcher.Invoke(() =>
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
                    //pbAdminPass.Password = "";
                    pbAdminPass.Password = config.AdminPassword;



                }
            });
        }

        #endregion

        #region Window Management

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

        private void Window_Closed(object sender, EventArgs e)
        {
            // Unregister observers to prevent memory leaks
            s_bl.Admin.RemoveClockObserver(clockObserver);
            s_bl.Admin.RemoveConfigObserver(configObserver);
            s_bl.Order.RemoveObserver(dashboardObserver);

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
    }

}
