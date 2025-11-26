namespace DO;
/// <summary>
/// Delivery Entity represents the assignment of an order to a courier and tracks its progress.
/// </summary>
/// <param name="ID">Unique ID of the delivery</param>
/// <param name="OrderID">ID of the assigned order</param>
/// <param name="CourierID">ID of the assigned courier</param>
/// <param name="DeliveryType">Type of delivery</param>
/// <param name="StartTime">Start time of the delivery</param>
/// <param name="ActualDistance">Actual distance traveled during delivery</param>
/// <param name="DeliveryEndType">Type of delivery completion</param>
/// <param name="EndTime">End time of the delivery</param>
public record Delivery
(
    int Id,
    int OrderID,
    int CourierID,
    DeliveryType DeliveryType,
    DateTime StartTime,
    double? ActualDistance = null,
    DeliveryEndType? DeliveryEndType = null,
    DateTime? EndTime = null
)
{
    /// <summary>
    /// Default constructor for stage 3.
    /// Initializes the record with default values.
    /// </summary>
    public Delivery()
        : this(0, 0, 0, DeliveryType.Car, DateTime.MinValue) { }
}
