namespace DO;
/// <summary>
/// Courier Entity represents a delivery courier with all its properties.
/// </summary>
/// <param name="ID">Unique ID of the courier (Teudat Zehut)</param>
/// <param name="FullName">Full name of the courier</param>
/// <param name="Phone">Courier's mobile phone number</param>
/// <param name="Email">Courier's email address</param>
/// <param name="Password">Courier's account password</param>
/// <param name="IsActive">Indicates whether the courier is currently active</param>
/// <param name="MaxDeliveryDistance">Maximum delivery distance (nullable)</param>
/// <param name="DeliveryType">Type of delivery (Car, Motorcycle, Bicycle, Walking)</param>
/// <param name="StartWorkDate">Date the courier started working in the company</param>
public record Courier
(
    int Id,
    string FullName,
    string Phone,
    string Email,
    string Password,
    bool IsActive,
    double? MaxDeliveryDistance,
    DeliveryType DeliveryType,
    DateTime StartWorkDate
)
{
    /// <summary>
    /// Default constructor for stage 3.
    /// </summary>
    public Courier() : this(0, "", "", "", "", false, null, DeliveryType.Car, DateTime.MinValue) { }
}
