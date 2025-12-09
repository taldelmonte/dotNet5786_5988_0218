
using DalApi;

namespace Dal;

/// <summary>
/// Implementation of IConfig interface that connects upper layers to DAL configuration.
/// </summary>
internal class ConfigImplementation : IConfig
{
    public int AdminID => Config.AdminID;
    string IConfig.AdminPassword { get => Config.AdminPassword; set => Config.AdminPassword=value; }

    /// <summary>
    /// System clock.
    /// </summary>
    public DateTime Clock
    {
        get => Config.Clock;
        set => Config.Clock = value;
    }

    /// <summary>
    /// Full company address.
    /// </summary>
    public string? FullAddress
    {
        get => Config.FullAddress;
        set => Config.FullAddress = value;
    }

    /// <summary>
    /// Latitude of the company location.
    /// </summary>
    public double? Latitude
    {
        get => Config.Latitude;
        set => Config.Latitude = value;
    }

    /// <summary>
    /// Longitude of the company location.
    /// </summary>
    public double? Longitude
    {
        get => Config.Longitude;
        set => Config.Longitude = value;
    }

    /// <summary>
    /// Maximum allowed delivery distance (km).
    /// </summary>
    public double? MaxRange
    {
        get => Config.MaxRange;
        set => Config.MaxRange = value;
    }

    /// <summary>
    /// Maximum delivery time for a delivery.
    /// </summary>
    public TimeSpan MaxDeliveryTime
    {
        get => Config.MaxDeliveryTime;
        set => Config.MaxDeliveryTime = value;
    }

    /// <summary>
    /// Risk range for late delivery tolerance.
    /// </summary>
    public TimeSpan RiskRange
    {
        get => Config.RiskRange;
        set => Config.RiskRange = value;
    }

    /// <summary>
    /// Inactivity threshold.
    /// </summary>
    public TimeSpan InactivityRange
    {
        get => Config.InactivityRange;
        set => Config.InactivityRange = value;
    }

    public double AverageSpeedCar => Config.AverageSpeedCar;
    public double AverageSpeedMotorcycle => Config.AverageSpeedMotorcycle;
    public double AverageSpeedBicycle => Config.AverageSpeedBicycle;
    public double AverageSpeedWalking => Config.AverageSpeedWalking;

    /// <summary>
    /// Resets configuration values to default.
    /// </summary>
    public void Reset()
    {
        Config.Reset();
    }
}


