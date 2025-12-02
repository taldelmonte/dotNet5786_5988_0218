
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



/// <summary>
/// Represents the role of a user in the system.
/// Used to differentiate between administrators and couriers for access control.
/// </summary>
public enum UserRole
{ /// <summary>
  /// Administrator role with full access to system management features.
  /// </summary>
    Admin,
    /// <summary>
    /// Courier role with access limited to order handling and delivery tasks.
    /// </summary>
    Courier
}

/// <summary>
/// Enum representing the fields by which a CourierInList can be sorted.
/// </summary>
public enum CourierSortBy
{
    Id,
    Name,
    IsActive,
    DeliveryType,
    StartWorkDate,
    TotalDeliveredOnTime,
    TotalDeliveredLate
}

/// <summary>
/// Enum representing fields by which OrderInList can be filtered or sorted.
/// </summary>
public enum OrderInListSortBy
{
    DeliveryId,
    OrderId,
    OrderType,
    AirDistance,
    Status,
    ScheduleStatus,
    TimeLeft,
    TotalProcessingTime,
    TotalDeliveries
}
/// <summary>
/// Enum representing fields by which ClosedDeliveryInList can be filtered or sorted.
/// </summary>
public enum ClosedDeliveryInListSortBy
{
    DeliveryId,
    OrderId,
    OrderType,
    Address,
    DeliveryType,
    ActualDistance,
    TotalTime,
    DeliveryEndType
}
/// <summary>
/// Enum representing fields by which OpenOrderInList can be filtered or sorted.
/// </summary>
public enum OpenOrderInListSortBy
{
    CourierId,
    OrderId,
    OrderType,
    Attributes,
    Address,
    AirDistance,
    ActualDistance,
    ActualEstimatedTime,
    ScheduleStatus,
    TimeLeft,
    MaxDeliveryTime
}
/// <summary>
/// Represents units of time used to advance the system clock.
/// </summary>
public enum TimeUnit
{
    Minute,
    Hour,
    Day,
    Month,
    Year
}