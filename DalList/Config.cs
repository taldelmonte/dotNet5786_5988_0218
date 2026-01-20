
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace Dal;

/// <summary>
/// Static class responsible for managing system configuration, global settings,
/// and auto-incrementing IDs. All properties and methods are synchronized for thread safety.
/// </summary>
internal static class Config
{
    // ====================
    // Running IDs
    // ====================

    // Order ID
    internal const int startOrderId = 1000;
    private static int nextOrderId = startOrderId;

    /// <summary>
    /// Gets the next available Order ID and increments the counter.
    /// This operation is thread-safe.
    /// </summary>
    internal static int NextOrderID 
    {
        [MethodImpl(MethodImplOptions.Synchronized)] 
        get => nextOrderId++; 
    }

    // Delivery ID
    internal const int startDeliveryId = 1000;
    private static int nextDeliveryId = startDeliveryId;
    
    /// <summary>
    /// Gets the next available Delivery ID and increments the counter.
    /// This operation is thread-safe.
    /// </summary>
    internal static int NextDeliveryID
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get => nextDeliveryId++; 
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
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set; 
    } = DateTime.Now;

    // Admin credentials
    /// <summary>
    /// Gets or sets the Administrator ID for system login.
    /// </summary>
    internal static int AdminID 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = 206565988;
   
    /// <summary>
    /// Gets or sets the hashed password for the Administrator.
    /// </summary>
    internal static string AdminPassword 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = HashPassword("tp&DP2026");

    // Default delivery address and location
    /// <summary>
    /// Gets or sets the textual address of the company headquarters.
    /// </summary>
    internal static string? FullAddress 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = "HaMasger St 20, Tel Aviv-Yafo, Israel";

    /// <summary>
    /// Gets or sets the latitude coordinate of the company headquarters.
    /// </summary>
    internal static double? Latitude 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set; 
    } = 32.061897;

    /// <summary>
    /// Gets or sets the longitude coordinate of the company headquarters.
    /// </summary>
    internal static double? Longitude 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set; 
    } = 34.780524;

    // Maximum distance for delivery (km)
    /// <summary>
    /// Gets or sets the maximum delivery radius (in kilometers) from the headquarters.
    /// </summary>
    internal static double? MaxRange 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = 20.0;

    // Average speed per transport type (km/h)
    /// <summary>
    /// Gets or sets the average speed for cars (km/h).
    /// </summary>
    internal static double AverageSpeedCar 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = 50.0;
   
    /// <summary>
    /// Gets or sets the average speed for motorcycles (km/h).
    /// </summary>
    internal static double AverageSpeedMotorcycle 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = 40.0;

    /// <summary>
    /// Gets or sets the average speed for bicycles (km/h).
    /// </summary>
    internal static double AverageSpeedBicycle 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = 15.0;

    /// <summary>
    /// Gets or sets the average speed for walking couriers (km/h).
    /// </summary>
    internal static double AverageSpeedWalking 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = 5.0;

    // Maximum delivery time
    /// <summary>
    /// Gets or sets the maximum allowable time for a delivery to be completed.
    /// </summary>
    internal static TimeSpan MaxDeliveryTime 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = TimeSpan.FromDays(14);

    // Risk range (e.g., late delivery tolerance)
    /// <summary>
    /// Gets or sets the time threshold before a delivery status is considered 'At Risk'.
    /// </summary>
    internal static TimeSpan RiskRange 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = TimeSpan.FromDays(10);

    // Inactivity range (e.g., courier inactivity threshold)
    /// <summary>
    /// Gets or sets the allowed duration of inactivity before a resource is flagged.
    /// </summary>
    internal static TimeSpan InactivityRange 
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        get;
        [MethodImpl(MethodImplOptions.Synchronized)]
        set;
    } = TimeSpan.FromDays(20);

    // ====================
    // Reset method
    // ====================
    /// <summary>
    /// Resets all configuration properties and running IDs to their initial default values.
    /// This method is synchronized to ensure thread safety during reset.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    internal static void Reset()
    {
        // Reset running IDs
        nextOrderId = startOrderId;
        nextDeliveryId = startDeliveryId;

        // Reset system variables
        Clock = DateTime.Now;

        AdminID = 206565988;
        AdminPassword = HashPassword( "tp&DP2026") ;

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

    /// <summary>
    /// Helper method to encrypt a password using SHA256 hashing.
    /// </summary>
    /// <param name="password">The plain text password to hash.</param>
    /// <returns>The hexadecimal string representation of the hashed password.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)]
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

