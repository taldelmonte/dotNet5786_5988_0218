

namespace DalApi;
using DO;

/// <summary>
/// Interface for configuration settings that are accessible to upper layers (PL/BL).
/// </summary>
public interface IConfig
{
    int AdminID { get; }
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

    //עשיתי לבד בלי לבדוק עם פנינת
    double AverageSpeedCar { get; }
    double AverageSpeedMotorcycle { get; }
    double AverageSpeedBicycle { get; }
    double AverageSpeedWalking { get; }



    /// <summary>
    /// Resets configuration to default values.
    /// </summary>
    void Reset();

}
