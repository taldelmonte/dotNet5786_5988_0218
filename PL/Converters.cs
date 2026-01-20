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
    /// Converter to set an element's IsReadOnly property based on the current window mode.
    /// Logic: Returns True (ReadOnly) if the mode is "Update". 
    /// This prevents users from changing immutable fields (like IDs) once they are created.
    /// </summary>
    public class ConvertUpdateToTrue : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // If the bound string (e.g., ActionButtonContent) is "Update", set ReadOnly to true.
            return (string)value == "Update Order";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converter to toggle control visibility based on the action mode.
    /// Returns 'Visible' for "Update" mode and 'Collapsed' for "Add" mode.
    /// Useful for showing statistics or history that only exist for already saved entities.
    /// </summary>
    public class ConvertUpdateToVisible : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Statistical data (like Join Date) should only be visible when updating an existing entity
            return (string)value == "Update Order" ? Visibility.Visible : Visibility.Collapsed;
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
                // Cancellation is only allowed before the order reaches a final state.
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
            // Default to enabled if no value is provided (e.g., during initialization/Add mode).
            if (value == null) return true;

            // Safe string conversion to handle various enum or string inputs.
            string status = value.ToString();

            // Enable editing only for active delivery stages.
            if (status == "Open" || status == "InProgress" || status == "Ordered" || status == "PickedUp")
            {
                return true;
            }

            // Disable for final states (Delivered, Cancelled, Refused, etc.).
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Logic Inversion Converter: Converts a Boolean to WPF Visibility.
    /// Logic: True -> Collapsed, False -> Visible.
    /// Useful for showing "No Data Found" messages or placeholder UI when a condition is False.
    /// </summary>
    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // If the value is true, hide the element.
            if (value is bool boolValue && boolValue)
            {
                return Visibility.Collapsed;
            }
            // If the value is false, show the element.
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    
    public class TimeSpanToFriendlyTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TimeSpan ts)
            {
                if (ts.TotalSeconds < 0)
                {
                    return "⚠️ Time's Up!";
                }

                return ts.ToString(@"d\.hh\:mm\:ss");
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
  
    public class NotBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return false;
        }
    }
}

