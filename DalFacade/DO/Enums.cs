namespace DO;

/// <summary>
/// Represents the type of delivery a courier can perform.
/// </summary>
public enum DeliveryType
{
    /// <summary>
    /// Delivery performed using a car.
    /// </summary>
    Car,

    /// <summary>
    /// Delivery performed using a motorcycle.
    /// </summary>
    Motorcycle,

    /// <summary>
    /// Delivery performed using a bicycle.
    /// </summary>
    Bicycle,

    /// <summary>
    /// Delivery performed on foot.
    /// </summary>
    Walking
}



// Module OrderType.cs

/// <summary>
/// Represents the type of an order.
/// </summary>
public enum OrderType
{
    /// <summary>
    /// Normal order type.
    /// </summary>
    standard,

    /// <summary>
    /// Express order type.
    /// </summary>
    Express,

    /// <summary>
    /// PickupPoint order type.
    /// </summary>
    PickupPoint
}

// Module DeliveryEndType.cs

/// <summary>
/// Represents the completion type of a delivery.
/// </summary>
public enum DeliveryEndType
{
    /// <summary>
    /// The order was delivered and closed.
    /// </summary>
    Delivered,

    /// <summary>
    /// Customer refused to accept; the order returns to the company and is closed.
    /// </summary>
    Refused,

    /// <summary>
    /// The order was cancelled by the manager.
    /// </summary>
    Cancelled,

    /// <summary>
    /// Customer was not at home; the order returns to the company.
    /// </summary>
    NotAtHome,

    /// <summary>
    /// Delivery failed (e.g., route/distance calculation problem).
    /// </summary>
    Failed
}






