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
        private readonly BlApi.IBl bl = BlApi.Factory.Get();

        // Property to hold the dynamic text for the action button
        public string ActionButtonContent { get; set; }

        
        private readonly int requesterId = 325710218;// admin ID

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
                    CurrentCourier = bl.Courier.GetCourier(requesterId, id);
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
                // Perform action based on the mode determined in the constructor
                if (ActionButtonContent == "Add")
                {
                    // Add Mode: Call the BL Create function
                    bl.Courier.AddCourier(requesterId,CurrentCourier);
                    MessageBox.Show("Courier added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Update Mode: Call the BL Update function
                    bl.Courier.UpdateCourier(requesterId,CurrentCourier);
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
                CurrentCourier = bl.Courier.GetCourier(requesterId,id);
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
                bl.Courier.AddObserver(CurrentCourier!.Id, courierObserver);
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
                bl.Courier.RemoveObserver(CurrentCourier!.Id, courierObserver);
            }
        }
    }
}
