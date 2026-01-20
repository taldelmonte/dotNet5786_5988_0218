using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Dal;

/// <summary>
/// Static class responsible for managing system configuration, XML file paths, 
/// and auto-incrementing IDs. 
/// Data is persisted to and retrieved from the 'data-config.xml' file.
/// </summary>
internal static class Config
{
    // ====================
    // XML file names
    // ====================

    /// <summary>
    /// File name for the main configuration data.
    /// </summary>
    internal const string s_data_config_xml = "data-config.xml";
    /// <summary>
    /// File name for storing courier data.
    /// </summary>
    internal const string s_couriers_xml = "couriers.xml";
    /// <summary>
    /// File name for storing delivery data.
    /// </summary>
    internal const string s_deliverys_xml = "deliverys.xml";
    /// <summary>
    /// File name for storing order data.
    /// </summary>
    internal const string s_orders_xml = "orders.xml";

    // ====================
    // Running IDs
    // ====================

    /// <summary>
    /// Gets the next available Order ID and increments the counter in the XML configuration.
    /// </summary>
    internal static int NextOrderId
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get => XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextOrderId");
        [MethodImpl(MethodImplOptions.Synchronized)]
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextOrderId", value);
    }

    /// <summary>
    /// Gets the next available Delivery ID and increments the counter in the XML configuration.
    /// </summary>
    internal static int NextDeliveryId
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get => XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextDeliveryId");
        [MethodImpl(MethodImplOptions.Synchronized)]
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextDeliveryId", value);
    }

    // ====================
    // Other configuration variables
    // ====================

    /// <summary>
    /// Gets or sets the simulated system clock time.
    /// </summary>
    internal static DateTime Clock
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get => XMLTools.GetConfigDateVal(s_data_config_xml, "Clock");
        [MethodImpl(MethodImplOptions.Synchronized)]
        set => XMLTools.SetConfigDateVal(s_data_config_xml, "Clock", value);
    }

    /// <summary>
    /// Gets or sets the Administrator ID for system login.
    /// </summary>
    internal static int AdminID
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get => XMLTools.GetConfigIntVal(s_data_config_xml, "AdminID");
        [MethodImpl(MethodImplOptions.Synchronized)]
        set => XMLTools.SetConfigIntVal(s_data_config_xml, "AdminID", value);
    }

    /// <summary>
    /// Gets or sets the hashed password for the Administrator.
    /// </summary>
    internal static string AdminPassword
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return (string?)root.Element("AdminPassword") ?? "";
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AdminPassword")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the textual address of the company headquarters.
    /// </summary>
    internal static string? FullAddress
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return (string?)root.Element("FullAddress");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("FullAddress")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the latitude coordinate of the company headquarters.
    /// </summary>
    internal static double? Latitude
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDoubleNullable("Latitude");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("Latitude")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the longitude coordinate of the company headquarters.
    /// </summary>
    internal static double? Longitude
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDoubleNullable("Longitude");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("Longitude")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the maximum delivery radius (in kilometers) from the headquarters.
    /// </summary>
    internal static double? MaxRange
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDoubleNullable("MaxRange");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("MaxRange")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the average speed for cars (km/h).
    /// </summary>
    internal static double AverageSpeedCar
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedCar");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedCar")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the average speed for motorcycles (km/h).
    /// </summary>
    internal static double AverageSpeedMotorcycle
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedMotorcycle") ;
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedMotorcycle")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the average speed for bicycles (km/h).
    /// </summary>
    internal static double AverageSpeedBicycle
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedBicycle");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedBicycle")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the average speed for walking couriers (km/h).
    /// </summary>
    internal static double AverageSpeedWalking
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedWalking");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedWalking")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the maximum allowable time for a delivery to be completed.
    /// </summary>
    internal static TimeSpan MaxDeliveryTime
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return TimeSpan.Parse((string?)root.Element("MaxDeliveryTime") ?? "02:00:00");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("MaxDeliveryTime")?.SetValue(value.ToString());
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the time threshold before a delivery status is considered 'At Risk'.
    /// </summary>
    internal static TimeSpan RiskRange
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return TimeSpan.Parse((string?)root.Element("RiskRange") ?? "00:30:00");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("RiskRange")?.SetValue(value.ToString());
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Gets or sets the allowed duration of inactivity before a resource is flagged.
    /// </summary>
    internal static TimeSpan InactivityRange
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return TimeSpan.Parse((string?)root.Element("InactivityRange") ?? "01:00:00");
        }
        [MethodImpl(MethodImplOptions.Synchronized)]
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("InactivityRange")?.SetValue(value.ToString());
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    /// <summary>
    /// Resets the configuration XML file to its default initial values.
    /// This includes resetting IDs, Admin credentials, company location, and default speeds.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    internal static void Reset()
    {
        XElement root = new XElement("config"); 

        root.Add(new XElement("NextOrderId", 1000));
        root.Add(new XElement("NextDeliveryId", 1000));
        root.Add(new XElement("Clock", DateTime.Now.ToString()));

        root.Add(new XElement("AdminID", 206565988));
        root.Add(new XElement("AdminPassword", hashPassword("tp&DP2026")));

        root.Add(new XElement("FullAddress", "HaMasger St 20, Tel Aviv-Yafo, Israel"));
        root.Add(new XElement("Latitude", 32.061897.ToString(CultureInfo.InvariantCulture)));
        root.Add(new XElement("Longitude", 34.780524.ToString(CultureInfo.InvariantCulture)));

        root.Add(new XElement("MaxRange", 20.0.ToString(CultureInfo.InvariantCulture)));

        root.Add(new XElement("AverageSpeedCar", 50.0.ToString(CultureInfo.InvariantCulture)));
        root.Add(new XElement("AverageSpeedMotorcycle", 40.0.ToString(CultureInfo.InvariantCulture)));
        root.Add(new XElement("AverageSpeedBicycle", 15.0.ToString(CultureInfo.InvariantCulture)));
        root.Add(new XElement("AverageSpeedWalking", 5.0.ToString(CultureInfo.InvariantCulture)));

        root.Add(new XElement("MaxDeliveryTime", TimeSpan.FromDays(14).ToString()));
        root.Add(new XElement("RiskRange", TimeSpan.FromDays(10).ToString()));
        root.Add(new XElement("InactivityRange", TimeSpan.FromDays(20).ToString()));

        XMLTools.SaveListToXMLElement(root, s_data_config_xml);
    }

    /// <summary>
    /// Helper method to encrypt a password using SHA256 hashing.
    /// </summary>
    /// <param name="password">The plain text password to hash.</param>
    /// <returns>The hexadecimal string representation of the hashed password.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)]
    internal static string hashPassword(string password)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }
}