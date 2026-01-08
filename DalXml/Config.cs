using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Dal;

internal static class Config
{
    // ====================
    // XML file names
    // ====================

    internal const string s_data_config_xml = "data-config.xml";
    internal const string s_couriers_xml = "couriers.xml";
    internal const string s_deliverys_xml = "deliverys.xml";
    internal const string s_orders_xml = "orders.xml";
   
    // ====================
    // Running IDs
    // ====================

    internal static int NextOrderId
    {
        get => XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextOrderId");
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextOrderId", value);
    }
    internal static int NextDeliveryId
    {
        get => XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextDeliveryId");
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextDeliveryId", value);
    }

    // ====================
    // Other configuration variables
    // ====================

    internal static DateTime Clock
    {
        get => XMLTools.GetConfigDateVal(s_data_config_xml, "Clock");
        set => XMLTools.SetConfigDateVal(s_data_config_xml, "Clock", value);
    }

    internal static int AdminID
    {
        get => XMLTools.GetConfigIntVal(s_data_config_xml, "AdminID");
        set => XMLTools.SetConfigIntVal(s_data_config_xml, "AdminID", value);
    }

    internal static string AdminPassword
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return (string?)root.Element("AdminPassword") ?? "";
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AdminPassword")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static string? FullAddress
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return (string?)root.Element("FullAddress");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("FullAddress")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static double? Latitude
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDoubleNullable("Latitude");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("Latitude")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static double? Longitude
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDoubleNullable("Longitude");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("Longitude")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static double? MaxRange
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDoubleNullable("MaxRange");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("MaxRange")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static double AverageSpeedCar
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedCar");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedCar")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static double AverageSpeedMotorcycle
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedMotorcycle") ;
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedMotorcycle")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static double AverageSpeedBicycle
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedBicycle");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedBicycle")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static double AverageSpeedWalking
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return root.ToDouble("AverageSpeedWalking");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("AverageSpeedWalking")?.SetValue(value);
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static TimeSpan MaxDeliveryTime
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return TimeSpan.Parse((string?)root.Element("MaxDeliveryTime") ?? "02:00:00");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("MaxDeliveryTime")?.SetValue(value.ToString());
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static TimeSpan RiskRange
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return TimeSpan.Parse((string?)root.Element("RiskRange") ?? "00:30:00");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("RiskRange")?.SetValue(value.ToString());
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    internal static TimeSpan InactivityRange
    {
        get
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            return TimeSpan.Parse((string?)root.Element("InactivityRange") ?? "01:00:00");
        }
        set
        {
            XElement root = XMLTools.LoadListFromXMLElement(s_data_config_xml);
            root.Element("InactivityRange")?.SetValue(value.ToString());
            XMLTools.SaveListToXMLElement(root, s_data_config_xml);
        }
    }

    // ====================
    // Reset
    // ====================
    // בתוך הקובץ Dal/Config.cs

    internal static void Reset()
    {
        // 1. אנחנו יוצרים את האלמנט הראשי מחדש
        XElement root = new XElement("config"); // שיניתי לשם נפוץ יותר, אבל אפשר להשאיר data-config אם זה מה שהקוד שלך דורש

        // 2. מוסיפים את כל הנתונים בצורה ידנית ומפורשת
        // שימי לב: אנחנו לא משתמשים ב-Properties אלא בונים XML

        root.Add(new XElement("NextOrderId", 1000));
        root.Add(new XElement("NextDeliveryId", 1000));
        root.Add(new XElement("Clock", DateTime.Now.ToString()));

        root.Add(new XElement("AdminID", 325710218));
        root.Add(new XElement("AdminPassword", hashPassword("tp&DP1822")));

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
    /// Private helper function for password hashing (SHA256).
    /// Bonus: Encrypted storage in the database.
    /// </summary>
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