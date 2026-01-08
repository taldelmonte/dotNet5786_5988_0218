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

namespace PL.Order
{
    /// <summary>
    /// Interaction logic for OrderWindow.xaml
    /// </summary>
    public partial class OrderWindow : Window
    {
        // גישה לשכבת הלוגיקה העסקית
        private readonly IBl bl = Factory.Get();

        // משתנה לקביעת הטקסט על הכפתור (הוספה/עדכון)
        public string ActionButtonContent { get; set; }

        // מזהה המנהל (קבוע, כפי שנדרש בלוגיקה)
        private readonly int requesterId = 325710218;

        // תכונת תלות (Dependency Property) לבינדינג
        public BO.Order? CurrentOrder
        {
            get { return (BO.Order?)GetValue(CurrentOrderProperty); }
            set { SetValue(CurrentOrderProperty, value); }
        }

        public static readonly DependencyProperty CurrentOrderProperty =
            DependencyProperty.Register("CurrentOrder", typeof(BO.Order), typeof(OrderWindow), new PropertyMetadata(null));

        public OrderWindow() : this(0) { }

        /// <summary>
        /// בנאי החלון
        /// </summary>
        public OrderWindow(int id = 0)
        {
            ActionButtonContent = (id == 0) ? "Add" : "Update";

            try
            {
                if (id == 0)
                {
                    // אתחול אובייקט חדש במצב הוספה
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
                    // שליפה מה-BL במצב עדכון
                    CurrentOrder = bl.Order.GetOrder(requesterId, id);
                }
            }
            catch (Exception ex) // תפיסת שגיאות כמו "הזמנה לא קיימת"
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }

            InitializeComponent();
            this.DataContext = this;
        }

        /// <summary>
        /// כפתור הוספה / עדכון
        /// ה-PL לא בודק כלום! הוא שולח ל-BL. אם אסור לעדכן - ה-BL יזרוק שגיאה.
        /// </summary>
        private void btnAction_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ActionButtonContent == "Add")
                {
                    bl.Order.AddOrder(requesterId, CurrentOrder!);
                    MessageBox.Show("Order added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // אנו שולחים ל-BL גם אם ההזמנה סגורה. ה-BL כבר יזרוק Exception אם אסור לעדכן.
                    bl.Order.UpdateOrder(requesterId, CurrentOrder!);
                    MessageBox.Show("Order updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                this.Close();
            }
            catch (Exception ex)
            {
                // כאן נתפוס את ה-BlInvalidOperationException שלך (למשל: "Cannot update a closed order")
                MessageBox.Show(ex.Message, "Operation Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// כפתור ביטול הזמנה
        /// </summary>
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            // שאלת אישור היא אינטראקציית משתמש (UI), לכן היא מותרת ב-PL
            var result = MessageBox.Show(
                "Are you sure you want to cancel this order?",
                "Confirm Cancellation",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    // ה-PL לא בודק סטטוסים. ה-BL יזרוק שגיאה אם ההזמנה כבר סגורה או בוטלה.
                    bl.Order.CancelOrder(requesterId, CurrentOrder!.Id);

                    MessageBox.Show("Order canceled successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Cancellation Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ==========================================================
        // Observer Logic (עדכון תצוגה בלבד)
        // ==========================================================

        private void RefreshOrder()
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    if (CurrentOrder != null)
                    {
                        // טעינה מחדש כדי שהמסך יתעדכן בשינויים שה-BL ביצע
                        CurrentOrder = bl.Order.GetOrder(requesterId, CurrentOrder.Id);
                    }
                }
                catch
                {
                    this.Close();
                }
            });
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (CurrentOrder?.Id != 0)
            {
                bl.Order.AddObserver(CurrentOrder!.Id, RefreshOrder);
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (CurrentOrder?.Id != 0)
            {
                bl.Order.RemoveObserver(CurrentOrder!.Id, RefreshOrder);
            }
        }
    }
}
