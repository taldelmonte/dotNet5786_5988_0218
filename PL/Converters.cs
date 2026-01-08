using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace PL
{

    /// <summary>
    /// Converter to set IsReadOnly to True when the window is in 'Update' mode.
    /// This prevents sensitive data like ID from being changed after creation.
    /// </summary>


    public class ConvertUpdateToTrue : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // If the button content is "Update", the field should be ReadOnly
            return (string)value == "Update";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converter to manage control visibility based on the action mode.
    /// Returns Visible for 'Update' mode and Collapsed for 'Add' mode.
    /// </summary>
    public class ConvertUpdateToVisible : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Statistical data (like Join Date) should only be visible when updating an existing entity
            return (string)value == "Update" ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converter to hide the Cancel button if the order is already closed.
    /// Only Open or InProgress orders can be cancelled.
    /// </summary>
    public class StatusToCancelVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {

            
            if (value is BO.OrderStatus status)
            {
                if (status == BO.OrderStatus.Open || status == BO.OrderStatus.InProgress)
                {
                    return Visibility.Visible;
                }
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converter to disable the Update button if the order is closed.
    /// Returns True (Enabled) for Open/InProgress, False (Disabled) otherwise.
    /// </summary>
    public class StatusToIsEnabledConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // אם אין ערך (אולי בהוספה חדשה), נאפשר כברירת מחדל כדי לא לחסום סתם
            if (value == null) return true;

            // המרה בטוחה למחרוזת כדי למנוע בעיות של זיהוי טיפוסים
            string status = value.ToString();

            // נאפשר את הכפתור אך ורק אם הסטטוס הוא אחד מהבאים:
            if (status == "Open" || status == "InProgress" || status == "Ordered" || status == "PickedUp")
            {
                return true;
            }

            // בכל מקרה אחר (Delivered, Cancelled, Refused וכו') - נחזיר שקר (כפתור אפור)
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // אם הערך הוא "אמת", אנחנו רוצים להסתיר (Collapsed)
            // אם הערך הוא "שקר", אנחנו רוצים להציג (Visible)
            if (value is bool boolValue && boolValue)
            {
                return Visibility.Collapsed;
            }
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

