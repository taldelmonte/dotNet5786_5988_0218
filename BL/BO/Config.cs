
namespace BO;

public class Config
{
    
    /// <summary>
    /// Full company address.
    /// </summary>
     public string? FullAddress { get; set; }

    /// <summary>
    /// Latitude of the company location.
    /// </summary>
     public double? Latitude { get; set; }

    /// <summary>
    /// Longitude of the company location.
    /// </summary>
    public double? Longitude { get; set; }

    /// <summary>
    /// Maximum allowed delivery distance (km).
    /// </summary>
    public double? MaxRange { get; set; }

    /// <summary>
    /// Maximum delivery time.
    /// </summary>
     public TimeSpan MaxDeliveryTime { get; set; }

    /// <summary>
    /// Risk range for late delivery tolerance.
    /// </summary>
    public TimeSpan RiskRange { get; set; }

    /// <summary>
    /// Inactivity range threshold.
    /// </summary>
    public TimeSpan InactivityRange { get; set; }

    public int AdminID { get; set; }

    public string AdminPassword { get; set; }

    public double AverageSpeedCar { get; set; }
    public double AverageSpeedMotorcycle { get; set; }

    public double AverageSpeedBicycle { get; set; }

    public double AverageSpeedWalking { get; set; }


}
