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
}

