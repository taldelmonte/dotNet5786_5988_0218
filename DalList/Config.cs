
using System.Security.Cryptography;
using System.Text;

namespace Dal;

internal static class Config
{
    // ====================
    // Running IDs
    // ====================

    // Order ID
    internal const int startOrderId = 1000;
    private static int nextOrderId = startOrderId;
    internal static int NextOrderID { get => nextOrderId++; }

    // Delivery ID
    internal const int startDeliveryId = 1000;
    private static int nextDeliveryId = startDeliveryId;
    internal static int NextDeliveryID { get => nextDeliveryId++; }

    // ====================
    // Other configuration variables
    // ====================

    // System clock
    internal static DateTime Clock { get; set; } = DateTime.Now;

    // Admin credentials
    internal static int AdminID { get; set; } = 325710218;
    internal static string AdminPassword { get; set; } = HashPassword("tp&DP1822");

    // Default delivery address and location
    internal static string? FullAddress { get; set; } = "HaMasger St 20, Tel Aviv-Yafo, Israel";
    internal static double? Latitude { get; set; } = 32.061897;
    internal static double? Longitude { get; set; } = 34.780524;

    // Maximum distance for delivery (km)
    internal static double? MaxRange { get; set; } = 20.0;

    // Average speed per transport type (km/h)
    internal static double AverageSpeedCar { get; set; } = 50.0;
    internal static double AverageSpeedMotorcycle { get; set; } = 40.0;
    internal static double AverageSpeedBicycle { get; set; } = 15.0;
    internal static double AverageSpeedWalking { get; set; } = 5.0;

    // Maximum delivery time
    internal static TimeSpan MaxDeliveryTime { get; set; } = TimeSpan.FromDays(14);

    // Risk range (e.g., late delivery tolerance)
    internal static TimeSpan RiskRange { get; set; } = TimeSpan.FromDays(10);

    // Inactivity range (e.g., courier inactivity threshold)
    internal static TimeSpan InactivityRange { get; set; } = TimeSpan.FromDays(20);

    // ====================
    // Reset method
    // ====================
    internal static void Reset()
    {
        // Reset running IDs
        nextOrderId = startOrderId;
        nextDeliveryId = startDeliveryId;

        // Reset system variables
        Clock = DateTime.Now;

        AdminID = 325710218;
        AdminPassword = HashPassword( "tp&DP1822") ;

        FullAddress = "HaMasger St 20, Tel Aviv-Yafo, Israel";
        Latitude = 32.061897;
        Longitude = 34.780524;

        MaxRange = 20.0;

        AverageSpeedCar = 50.0;
        AverageSpeedMotorcycle = 40.0;
        AverageSpeedBicycle = 15.0;
        AverageSpeedWalking = 5.0;

        MaxDeliveryTime = TimeSpan.FromDays(14);
        RiskRange = TimeSpan.FromDays(10);
        InactivityRange = TimeSpan.FromDays(20);
    }

    private static string HashPassword(string password)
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

