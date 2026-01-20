using BlApi;
using BO;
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
using System.Text.RegularExpressions;
using PL.Helpers;

namespace PL.Order
{
    /// <summary>
    /// Interaction logic for OrderWindow.xaml.
    /// This window handles both adding a new order and updating/viewing an existing one.
    /// </summary>
    public partial class OrderWindow : Window
    {
        // Access to the Business Logic Layer (BL)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Admin ID retrieved from configuration for permission-based requests
        private readonly int requesterId = s_bl.Admin.GetConfig().AdminID;// admin ID

        // Stage 7: Mutex for synchronizing UI updates for a single order entity
        private readonly ObserverMutex _orderMutex = new();

        #region Dependency Properties
        /// <summary>
        /// Dependency Property for the Order entity to enable WPF Data Binding.
        /// This allows the UI to update automatically when the object changes.
        /// </summary>
        public string ActionButtonContent
        {
            get { return (string)GetValue(ActionButtonContentProperty); }
            set { SetValue(ActionButtonContentProperty, value); }
        }

        public static readonly DependencyProperty ActionButtonContentProperty =
            DependencyProperty.Register("ActionButtonContent", typeof(string), typeof(OrderWindow), new PropertyMetadata(string.Empty));


        public BO.Order? CurrentOrder
        {
            get { return (BO.Order?)GetValue(CurrentOrderProperty); }
            set { SetValue(CurrentOrderProperty, value); }
        }

        public static readonly DependencyProperty CurrentOrderProperty =
            DependencyProperty.Register("CurrentOrder", typeof(BO.Order), typeof(OrderWindow), new PropertyMetadata(null));
        #endregion

        // Default constructor calls the ID constructor with 0 (Add Mode)
        public OrderWindow() : this(0) { }

        /// <summary>
        /// Primary Constructor for the Order Window.
        /// </summary>
        /// <param name="id">Order ID. Use 0 for "Add Mode", otherwise "Update Mode".</param>
        public OrderWindow(int id = 0)
        {

            InitializeComponent();
            this.Loaded += Window_Loaded;
            this.Closing += Window_Closing;

            // Determine the mode based on whether an ID was provided
            ActionButtonContent = (id == 0) ? "Add Order" : "Update Order";

            try
            {
                if (id == 0)
                {
                    // Add Mode: Initialize a new order object with default values
                    CurrentOrder = new BO.Order()
                    {
                        OpenTime = DateTime.Now,
                        Status = OrderStatus.Open,
                        Deliveries = new List<DeliveryPerOrderInList>(),
                        Attributes = 0
                    };
                }
                else
                {
                    // Update Mode: Fetch existing order data from the Business Logic layer
                    CurrentOrder = s_bl.Order.GetOrder(requesterId, id);
                }
            }
            catch (Exception ex)
            {
                // Handle cases where the order might not exist or data loading fails
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }

            // Set the DataContext to 'this' to enable binding to ActionButtonContent and CurrentOrder
            //this.DataContext = this;
        }

        /// <summary>
        /// Handles the primary action button click (Add or Update).
        /// Note: Validation logic is handled in the BL layer; the PL catches and displays exceptions.
        /// </summary>
        private async void btnAction_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ActionButtonContent == "Add Order")
                {
                    // Call BL to add a new order
                    await s_bl.Order.AddOrder(requesterId, CurrentOrder!);
                    MessageBox.Show("Order added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Call BL to update existing order. BL will throw an exception if the order is already closed.
                    await s_bl.Order.UpdateOrder(requesterId, CurrentOrder!);
                    MessageBox.Show("Order updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                this.Close();// Return to previous screen after success
            }
            catch (BlValidationException ex)
            {
                MessageBox.Show(ex.Message, "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (BlDoesNotExistException ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                // Catch logical exceptions (e.g., trying to update a closed order or invalid data)
                MessageBox.Show(ex.Message, "Operation Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Handles the "Cancel Order" button click.
        /// Prompts for user confirmation before proceeding with the BL call.
        /// </summary>
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            // Confirmation dialog is a UI concern, so it is handled here in the PL
            var result = MessageBox.Show(
                "Are you sure you want to cancel this order?",
                "Confirm Cancellation",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // Request the BL to cancel the order. BL validates if cancellation is allowed.
                    s_bl.Order.CancelOrder(requesterId, CurrentOrder!.Id);

                    MessageBox.Show("Order canceled successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Cancellation Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Observer Logic 

        /// <summary>
        /// Refresh logic called by the Observer pattern.
        /// Re-fetches the order data to ensure the UI stays in sync with external changes.
        /// </summary>
        private void RefreshOrder()
        {
            // Check if update is already in progress
            if (_orderMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            // Execute on UI Thread
            Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    if (CurrentOrder != null)
                    {
                        // Re-load the item from the Business Logic layer
                        // Note: Using synchronous GetOrder here inside Dispatcher is acceptable if GetOrder is sync in BL.
                        // If GetOrder became Async in BL (like GetCourier), you should use 'await' here.
                        // Assuming GetOrder is synchronous based on previous code snippets:
                        var freshOrder = s_bl.Order.GetOrder(requesterId, CurrentOrder.Id);

                        CurrentOrder = null; // Trigger UI refresh
                        CurrentOrder = freshOrder;
                    }
                }
                catch
                {
                    // If the item can no longer be found (e.g., deleted), close the window
                    this.Close();
                }

                // Check for restart request
                if (await _orderMutex.UnsetLoadInProgressAndCheckRestartRequested())
                {
                    RefreshOrder();
                }
            });
        }

        /// <summary>
        /// Registers this window as an observer for the specific order upon loading.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Only observe if we are in "Update Mode" (ID is not 0)
            if (CurrentOrder?.Id != 0)
            {
                s_bl.Order.AddObserver(CurrentOrder!.Id, RefreshOrder);
            }
        }

        /// <summary>
        /// Unregisters the observer when the window is closed to prevent memory leaks.
        /// </summary>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (CurrentOrder?.Id != 0)
            {
                s_bl.Order.RemoveObserver(CurrentOrder!.Id, RefreshOrder);
            }
        }

        /// <summary>
        /// Event handler to prevent typing non-English characters.
        /// Allows only: English letters (a-z, A-Z), Numbers (0-9), space, comma, dot, and dash.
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
        /// Event handler to prevent PASTING non-English text (Ctrl+V).
        /// Safe version: Prevents crashes by handling clipboard access carefully.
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
                                            "Paste Error",
                                            MessageBoxButton.OK,
                                            MessageBoxImage.Warning);
                        }));
                    }
                }
                else
                {
                    e.CancelCommand();
                }
            }
            catch (Exception)
            {
                e.CancelCommand();
            }
        }
    }
}
