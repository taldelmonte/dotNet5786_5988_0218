

namespace DalApi;
using DO;

/// <summary>
/// Interface for configuration settings that are accessible to upper layers (PL/BL).
/// </summary>
public interface IConfig
{
    int AdminID { get; set; }
    string AdminPassword { get; set; }
    /// <summary>
    /// System clock.
    /// </summary>
    DateTime Clock { get; set; }

    /// <summary>
    /// Full company address.
    /// </summary>
    string? FullAddress { get; set; }

    /// <summary>
    /// Latitude of the company location.
    /// </summary>
    double? Latitude { get; set; }

    /// <summary>
    /// Longitude of the company location.
    /// </summary>
    double? Longitude { get; set; }

    /// <summary>
    /// Maximum allowed delivery distance (km).
    /// </summary>
    double? MaxRange { get; set; }

    /// <summary>
    /// Maximum delivery time.
    /// </summary>
    TimeSpan MaxDeliveryTime { get; set; }

    /// <summary>
    /// Risk range for late delivery tolerance.
    /// </summary>
    TimeSpan RiskRange { get; set; }

    /// <summary>
    /// Inactivity range threshold.
    /// </summary>
    TimeSpan InactivityRange { get; set; }

    /// <summary>
    /// Average speed of a car (in km/h).
    /// </summary>
    double AverageSpeedCar { get; set; }

    /// <summary>
    /// Average speed of a motorcycle (in km/h).
    /// </summary>
    double AverageSpeedMotorcycle { get; set; }
    
    /// <summary>
    /// Average speed of a bicycle (in km/h).
    /// </summary>
    double AverageSpeedBicycle { get; set; }

    /// <summary>
    /// Average walking speed (in km/h).
    /// </summary>
    double AverageSpeedWalking { get; set; }

    /// <summary>
    /// Resets configuration to default values.
    /// </summary>
    void Reset();

}
