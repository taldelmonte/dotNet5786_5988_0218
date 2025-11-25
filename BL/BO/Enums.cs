
namespace BO;

/// <summary>
/// Delivery method used by the courier (BO layer enum).
/// </summary>
public enum DeliveryType
{
    Car,
    Motorcycle,
    Bicycle,
    Walking
}

/// <summary>
/// Represents the type of an order in the business logic layer.
/// Derived from DO.OrderType.
/// </summary>
public enum OrderType
{
    /// <summary>
    /// Standard order type.
    /// </summary>
    Standard,

    /// <summary>
    /// Express order type.
    /// </summary>
    Express,

    /// <summary>
    /// Pickup point order type.
    /// </summary>
    PickupPoint
}

/// <summary>
/// Represents the status of an order in the business logic layer.
/// Computed based on DO.Order and DO.Delivery.
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// The order is open: not yet handled by any courier and not closed.
    /// </summary>
    Open,

    /// <summary>
    /// The order is currently being handled by a courier.
    /// </summary>
    InProgress,

    /// <summary>
    /// The order is closed and delivered successfully.
    /// </summary>
    Delivered,

    /// <summary>
    /// The order is closed, but the customer refused to accept it.
    /// </summary>
    Refused,

    /// <summary>
    /// The order is closed and was cancelled.
    /// </summary>
    Cancelled
}

/// <summary>
/// Represents the schedule/ontime status of an order in the business logic layer.
/// Computed based on DO.Order, DO.Delivery, and configuration data.
/// </summary>
public enum ScheduleStatus
{
    /// <summary>
    /// Order is open or in progress, and there is enough time to complete it within the company's maximum delivery time.
    /// </summary>
    OnTime,

    /// <summary>
    /// Order is open or in progress, and the remaining time until maximum delivery time is less than the risk threshold.
    /// </summary>
    InRisk,

    /// <summary>
    /// Order is open or in progress and the maximum delivery time has passed, or order is closed after the maximum delivery time.
    /// </summary>
    Late
}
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


