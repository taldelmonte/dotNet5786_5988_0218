using DalApi;

namespace Dal;

/// <summary>
/// Implementation of IConfig interface that connects upper layers to DAL configuration.
/// </summary>
internal class ConfigImplementation : IConfig
{
    /// <summary>
    /// Admin ID.
    /// </summary>
    public int AdminID
    {
        get => Config.AdminID;
        set => Config.AdminID = value;
    }
    /// <summary>
    /// Admin Password.
    /// </summary>
    public string AdminPassword
    {
        get => Config.AdminPassword;
        set => Config.AdminPassword = value;
    }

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

    
    /// <summary>
    /// Resets configuration values to default.
    /// </summary>
    public void Reset()
    {
        Config.Reset();
    }

    /// <summary>
    /// Average speed for Car (km/h).
    /// </summary>
    public double AverageSpeedCar
    {
        get => Config.AverageSpeedCar;
        set => Config.AverageSpeedCar = value;
    }

    /// <summary>
    /// Average speed for Motorcycle (km/h).
    /// </summary>
    public double AverageSpeedMotorcycle
    {
        get => Config.AverageSpeedMotorcycle;
        set => Config.AverageSpeedMotorcycle = value;
    }

    /// <summary>
    /// Average speed for Bicycle (km/h).
    /// </summary>
    public double AverageSpeedBicycle
    {
        get => Config.AverageSpeedBicycle;
        set => Config.AverageSpeedBicycle = value;
    }

    /// <summary>
    /// Average speed for Walking (km/h).
    /// </summary>
    public double AverageSpeedWalking
    {
        get => Config.AverageSpeedWalking;
        set => Config.AverageSpeedWalking = value;
    }
}


