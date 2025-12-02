namespace DO;
/// <summary>
/// Courier Entity represents a delivery courier in the system
/// </summary>
/// <param name="Id">Unique personal Id of the courier</param>
/// <param name="FullName">Full name of the courier</param>
/// <param name="Phone">Mobile phone number of the courier</param>
/// <param name="Email">Email address of the courier</param>
/// <param name="Password">Login password of the courier</param>
/// <param name="IsActive">Indicates whether the courier is currently active</param>
/// <param name="DeliveryType">Type of delivery vehicle used by the courier</param>
/// <param name="StartWorkDate">Date when the courier started working</param>
/// <param name="MaxDeliveryDistance">Maximum delivery distance allowed (default empty)</param>
public record Courier
(
    int Id,
    string FullName,
    string Phone,
    string Email,
    string Password,
    bool IsActive,
    DeliveryType DeliveryType,
    DateTime StartWorkDate,
    double? MaxDeliveryDistance = null

)
{
    /// <summary>
    /// Default constructor for stage 3.
    /// </summary>
    public Courier() : this(0, "", "", "", "", true ,DeliveryType.Car, DateTime.Now) { }
}
