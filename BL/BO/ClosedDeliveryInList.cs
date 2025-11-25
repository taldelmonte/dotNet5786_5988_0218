
namespace BO;
using Helpers;

/// <summary>
/// Represents a single closed delivery in a list of deliveries for a courier.
/// Read-only entity for display in the courier's delivery history screen.
/// </summary>

public class ClosedDeliveryInList
{
    /// <summary>
    /// Delivery ID.
    /// Not shown in UI.
    /// Source: DO.Delivery
    /// </summary>
    public int DeliveryId { get; init; }

    /// <summary>
    /// Order ID.
    /// Source: DO.Delivery
    /// </summary>
    public int OrderId { get; init; }

    /// <summary>
    /// Type of the order.
    /// Source: DO.Order
    /// </summary>
    public OrderType OrderType { get; init; }

    /// <summary>
    /// Full address of the order.
    /// Source: DO.Order
    /// </summary>
    public string Address { get; init; }

    /// <summary>
    /// Type of delivery.
    /// Source: DO.Delivery
    /// </summary>
    public DeliveryType DeliveryType { get; init; }

    /// <summary>
    /// Actual distance in km from company's location.
    /// Nullable if not yet calculated.
    /// Source: DO.Delivery
    /// </summary>
    public double? ActualDistance { get; init; }

    /// <summary>
    /// Total time spent to complete the delivery.
    /// Calculated as the difference between start and end time.
    /// </summary>
    public TimeSpan TotalTime { get; init; }

    /// <summary>
    /// Delivery completion type (Delivered, Refused, etc.)
    /// Nullable if not yet assigned.
    /// Source: DO.Delivery
    /// </summary>
    public DeliveryEndType? DeliveryEndType { get; init; }

    /// <summary>
    /// Debug string generated via reflection by extension method.
    /// </summary>
    public override string ToString() => this.ToStringProperty();
}
