

namespace BO;
using Helpers;

/// <summary>
/// Logical entity representing an order currently being handled by a courier.
/// Read-only entity, appears inside BO.Courier.
/// </summary>

public class OrderInProgress
{
    /// <summary>
    /// Identifier of the delivery entity (DO.Delivery).
    /// Not shown in UI, used for internal reference.
    /// </summary>
    public int DeliveryId { get; init; }

    /// <summary>
    /// Identifier of the order (DO.Order).
    /// </summary>
    public int OrderId { get; init; }

    /// <summary>
    /// Type of the order (defined in BO enums).
    /// </summary>
    public OrderType OrderType { get; init; }

    /// <summary>
    /// Text description of the order.
    /// Taken from DO.Order.
    /// Nullable by definition.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Full address of the order destination.
    /// Taken from DO.Order.
    /// </summary>
    public string Address { get; init; }

    /// <summary>
    /// Straight-line (air) distance from courier base to destination.
    /// Calculated in BL.
    /// </summary>
    public double AirDistance { get; init; }

    /// <summary>
    /// Actual travel distance.
    /// Taken from DO.Delivery.
    /// Nullable by definition.
    /// </summary>
    public double? ActualDistance { get; init; }

    /// <summary>
    /// Full name of the customer (from DO.Order).
    /// </summary>
    public string CustomerName { get; init; }

    /// <summary>
    /// Phone number of the customer (from DO.Order).
    /// </summary>
    public string CustomerPhone { get; init; }

    /// <summary>
    /// Time the order was opened (from DO.Order).
    /// </summary>
    public DateTime OrderCreated { get; init; }

    /// <summary>
    /// Time the delivery process started (from DO.Delivery).
    /// </summary>
    public DateTime DeliveryStarted { get; init; }

    /// <summary>
    /// Expected delivery time.
    /// Calculated in BL based on delivery type and distance.
    /// </summary>
    public DateTime ExpectedDeliveryTime { get; init; }

    /// <summary>
    /// Maximum allowed delivery time.
    /// Calculated in BL based on company configuration and creation time.
    /// </summary>
    public DateTime MaxDeliveryTime { get; init; }

    /// <summary>
    /// Status of the order regarding delivery progress.
    /// Calculated in BL.
    /// </summary>
    public OrderStatus OrderStatus { get; init; }

    /// <summary>
    /// Status regarding delivery schedule (on-time, late, etc).
    /// Calculated in BL.
    /// </summary>
    public ScheduleStatus ScheduleStatus { get; init; }

    /// <summary>
    /// Remaining time until the order reaches its maximum delivery time.
    /// Calculated in BL using DateTime.Now.
    /// </summary>
    public TimeSpan TimeRemaining { get; init; }

    /// <summary>
    /// String representation using reflection (debug only).
    /// </summary>
    public override string ToString() => this.ToStringProperty();
}
