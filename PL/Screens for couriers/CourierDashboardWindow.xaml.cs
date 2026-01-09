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
    /// Interaction logic for CourierDashboardWindow.xaml
    /// </summary>
    public partial class CourierDashboardWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        
        private int _courierId;
        private double? _maxCompanyDistance;

        // Dependency Property לשליח
        public BO.Courier CurrentCourier
        {
            get { return (BO.Courier)GetValue(CurrentCourierProperty); }
            set { SetValue(CurrentCourierProperty, value); }
        }
        public static readonly DependencyProperty CurrentCourierProperty =
            DependencyProperty.Register("CurrentCourier", typeof(BO.Courier), typeof(CourierDashboardWindow));

        // Dependency Property להזמנה בטיפול
        public BO.OrderInProgress? CurrentOrder
        {
            get { return (BO.OrderInProgress?)GetValue(CurrentOrderProperty); }
            set { SetValue(CurrentOrderProperty, value); }
        }
        public static readonly DependencyProperty CurrentOrderProperty =
            DependencyProperty.Register("CurrentOrder", typeof(BO.OrderInProgress), typeof(CourierDashboardWindow));

        // Dependency Property לנראות (האם יש הזמנה פעילה)
        public bool IsOrderActive
        {
            get { return (bool)GetValue(IsOrderActiveProperty); }
            set { SetValue(IsOrderActiveProperty, value); }
        }
        public static readonly DependencyProperty IsOrderActiveProperty =
            DependencyProperty.Register("IsOrderActive", typeof(bool), typeof(CourierDashboardWindow));

        // עזרים ויזואליים לסטטוס
        public string StatusText => CurrentCourier?.IsActive == true ? "Active" : "Inactive";
        public Brush StatusColor => CurrentCourier?.IsActive == true ? Brushes.Green : Brushes.Red;

        public CourierDashboardWindow(int courierId)
        {
            InitializeComponent();
            _courierId = courierId;
            _maxCompanyDistance = s_bl.Admin.GetConfig().MaxRange;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // רישום לקבלת עדכונים בזמן אמת (Stage 5 Observer)
            // אנו מעבירים את ה-ID של השליח ואת הפונקציה שתרענן את המסך
            try
            {
                s_bl.Courier.AddObserver(_courierId, () => Dispatcher.Invoke(RefreshData));
            }
            catch { /* התעלמות אם ה-Observer לא נתמך עדיין */ }

            RefreshData();
        }

        // הסרת הרישום בסגירת החלון כדי למנוע זליגת זיכרון
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                s_bl.Courier.RemoveObserver(_courierId, () => Dispatcher.Invoke(RefreshData));
            }
            catch { }
        }

        private void RefreshData()
        {
            try
            {
                // טעינת השליח מחדש מה-BL
                // שינוי: שימוש ב-GetCourier עם requesterId (_courierId)
                CurrentCourier = s_bl.Courier.GetCourier(_courierId, _courierId);

                // --- התוספת החשובה: הכנסת הסיסמה לתיבה המוסתרת ---
                if (CurrentCourier != null && !string.IsNullOrEmpty(CurrentCourier.Password))
                {
                    // בדיקה כדי למנוע איפוס אם הסיסמה כבר מוצגת נכון
                    if (pbPassword.Password != CurrentCourier.Password)
                    {
                        pbPassword.Password = CurrentCourier.Password;
                    }
                }

                // עדכון הזמנה שבטיפול
                CurrentOrder = CurrentCourier.CurrentOrder;
                IsOrderActive = (CurrentOrder != null);

                // רענון ה-UI מתבצע אוטומטית ע"י ה-Dependency Properties
            }
            catch (Exception ex)
            {
                // אם השליח נמחק או שיש שגיאה קריטית
                MessageBox.Show($"Error loading data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        // עדכון פרטי שליח
        private void btnUpdateCourier_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. בדיקת מרחק מירבי
                if (CurrentCourier.MaxDistance == null || CurrentCourier.MaxDistance > _maxCompanyDistance)
                {
                    MessageBox.Show($"Max distance cannot exceed company limit ({_maxCompanyDistance} km).", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 2. בדיקת שינוי רכב באמצע משלוח
                // שינוי: שימוש ב-GetCourier לשליפת הנתונים הישנים
                var oldData = s_bl.Courier.GetCourier(_courierId, _courierId);

                if (IsOrderActive && oldData.DeliveryType != CurrentCourier.DeliveryType)
                {
                    MessageBox.Show("Cannot change vehicle type while a delivery is in progress!", "Action Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                    RefreshData(); // שחזור הערך הישן
                    return;
                }

                // שינוי: שימוש ב-UpdateCourier עם requesterId
                s_bl.Courier.UpdateCourier(_courierId, CurrentCourier);

                MessageBox.Show("Details updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                // אין חובה לקרוא ל-RefreshData אם ה-Observer עובד, אבל זה לא מזיק
                RefreshData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Update failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                RefreshData();
            }
        }

        // בחירת הזמנה חדשה
        private void btnPickOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!CurrentCourier.IsActive)
            {
                MessageBox.Show("Inactive couriers cannot pick orders.", "Access Denied", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // כאן ייפתח חלון בחירת הזמנה (יש לממש בהמשך)
            new OrderSelectionWindow(_courierId).ShowDialog();
            // רענון לאחר בחירה פוטנציאלית
            RefreshData();
        }

        // סיום טיפול בהזמנה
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

        // היסטוריה
        private void btnHistory_Click(object sender, RoutedEventArgs e)
        {
            new CourierHistoryWindow(_courierId).Show();
        }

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
