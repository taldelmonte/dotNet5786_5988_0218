namespace DO;
/// <summary>
/// Order Entity represents a customer order with all its properties.
/// </summary>
/// <param name="ID">Unique ID of the order</param>
/// <param name="OrderType">Type of the order (enum)</param>
/// <param name="Description">Description of the order</param>
/// <param name="FullAddress">Full address for delivery</param>
/// <param name="Latitude">Latitude of the delivery address</param>
/// <param name="Longitude">Longitude of the delivery address</param>
/// <param name="CustomerName">Name of the customer</param>
/// <param name="CustomerPhone">Customer's mobile phone number</param>
/// <param name="WeightVolume">Weight/volume of the order</param>
/// <param name="OrderDate">Date and time the order was placed</param>
public record Order
(   int Id,
    OrderType OrderType,
    string? Description,
    string FullAddress,
    double Latitude,
    double Longitude,
    string CustomerName,
    string CustomerPhone,
    double? WeightVolume,
    DateTime OrderDate
)
{
    /// <summary>
    /// Default empty constructor.
    /// </summary>
    public Order() : this(0, OrderType.standard, null, "", 0.0, 0.0, "", "", null, DateTime.MinValue) { }
}
