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
        /// <summary>
        /// Constructor: Initializes the window and subscribes to lifecycle events
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
            this.Loaded += Window_Loaded;
            this.Closed += Window_Closed;
        }

        // ==========================================
        // Dependency Properties for Data Binding
        // ==========================================

        /// <summary>
        /// Dependency Property for the System Clock.
        /// Allows the UI to bind and update automatically when the time changes.
        /// </summary>
        public DateTime CurrentTime
        {
            get { return (DateTime)GetValue(CurrentTimeProperty); }
            set { SetValue(CurrentTimeProperty, value); }
        }
        public static readonly DependencyProperty CurrentTimeProperty =
            DependencyProperty.Register("CurrentTime", typeof(DateTime), typeof(MainWindow));

        /// <summary>
        /// Dependency Property for System Configuration.
        /// Allows binding configuration parameters (like ranges and speeds) to the UI.
        /// </summary>
        public BO.Config Configuration
        {
            get { return (BO.Config)GetValue(ConfigurationProperty); }
            set { SetValue(ConfigurationProperty, value); }
        }
        public static readonly DependencyProperty ConfigurationProperty =
           DependencyProperty.Register("Configuration", typeof(BO.Config), typeof(MainWindow));


        // ==========================================
        // Event Handlers for UI Controls
        // ==========================================

        /// <summary>
        /// Updates the system configuration based on the values in the text boxes
        /// </summary>
        private void btnUpdateConfig_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.SetConfig(Configuration);
        }

        // --- Clock Advancement Buttons ---
        private void btnAddOneMinute_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.Minute);
        }
        private void btnAddOneHour_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.Hour);
        }
        private void btnAddOneDay_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.Day);
        }
        private void btnAddOneMonth_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.Month);
        }
        private void btnAddOneYear_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.Year);
        }

        // ==========================================
        // Observer Methods (Automatic Updates)
        // ==========================================
        
        /// <summary>
        /// Observer method for the system clock - updates whenever the time changes
        /// </summary>
        private void clockObserver()
        {
            Dispatcher.Invoke(() =>
            {
                // Update the CurrentTime dependency property
                CurrentTime = s_bl.Admin.GetClock();
            });
        }
        /// <summary>
        /// Observer method for configuration - updates when parameters change
        /// </summary>
        private void configObserver()
        {
            Dispatcher.Invoke(() =>
            {
                // Update the Configuration object from the BL
                Configuration = s_bl.Admin.GetConfig();
            });
        }

        // ==========================================
        // Window Lifecycle Events
        // ==========================================

        /// <summary>
        /// Handles the Window Loaded event.
        /// Initializes data and registers observers for real-time updates.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Load initial values
            CurrentTime = s_bl.Admin.GetClock();
            Configuration = s_bl.Admin.GetConfig();

            // Register observers
            s_bl.Admin.AddClockObserver(clockObserver);
            s_bl.Admin.AddConfigObserver(configObserver);
        }
        /// <summary>
        /// Handles the Window Closed event.
        /// Unregisters observers to prevent memory leaks.
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            s_bl.Admin.RemoveClockObserver(clockObserver);
            s_bl.Admin.RemoveConfigObserver(configObserver);
        }

        // ==========================================
        // Navigation Buttons
        // ==========================================

        /// <summary>
        /// Opens the Courier List window in non-modal mode
        /// </summary>
        private void btnShowList_Click(object sender, RoutedEventArgs e)
        {
            new Courier.CourierListWindow().Show();
        }


        // ==========================================
        // Initialize and Reset Database Buttons
        // ==========================================

        /// <summary>
        /// Helper method to close all open windows except the main window
        /// </summary>
        private void CloseOtherWindows()
        {
            // Create a list of windows to close to avoid "Collection Modified" exception
            List<Window> windowsToClose = new List<Window>();

            foreach (Window w in Application.Current.Windows)
            {
                if (w != this) // Don't close the Main Window
                {
                    windowsToClose.Add(w);
                }
            }

            // Close the collected windows
            foreach (Window w in windowsToClose)
            {
                w.Close();
            }
        }

        /// <summary>
        /// Initializes the database with mock data after confirmation
        /// </summary>
        private void btnInitDB_Click(object sender, RoutedEventArgs e)
        {
            // 1. Confirmation Message
            if (MessageBox.Show("Are you sure you want to initialize the database? This will overwrite existing data.",
                                "Initialize Database",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                // 2. Close other windows
                CloseOtherWindows();

                // 3. Change cursor to Wait (Hourglass)
                Mouse.OverrideCursor = Cursors.Wait;

                try
                {
                    // 4. Call BL to initialize
                    s_bl.Admin.InitializeDB();

                    // Optional: Force config update if needed, though observers should handle it
                    // Configuration = s_bl.Admin.GetConfig();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error initializing DB: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    // 5. Restore default cursor
                    Mouse.OverrideCursor = null;
                }
            }
        }

        /// <summary>
        /// Resets the database (clears all data) after confirmation
        /// </summary>
        private void btnResetDB_Click(object sender, RoutedEventArgs e)
        {
            // 1. Confirmation Message
            if (MessageBox.Show("Are you sure you want to RESET the database? All data will be lost!",
                                "Reset Database",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                // 2. Close other windows
                CloseOtherWindows();

                // 3. Change cursor to Wait
                Mouse.OverrideCursor = Cursors.Wait;

                try
                {
                    // 4. Call BL to reset
                    s_bl.Admin.ResetDB();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error resetting DB: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    // 5. Restore default cursor
                    Mouse.OverrideCursor = null;
                }
            }
        }

    }
}