
namespace BO;
using Helpers;

/// <summary>
/// Represents a single order in a list of orders.
/// Read-only entity for display in the manager's screen.
/// </summary>
public class OrderInList
{
    /// <summary>
    /// Delivery ID of the order's last delivery.
    /// Nullable if no delivery has been made yet.
    /// Source: DO.Delivery
    /// </summary>
    public int? DeliveryId { get; init; }

    /// <summary>
    /// Order ID.
    /// Source: DO.Order
    /// </summary>
    public int OrderId { get; init; }

    /// <summary>
    /// Type of the order.
    /// Source: DO.Order
    /// </summary>
    public OrderType OrderType { get; init; }

    /// <summary>
    /// Air distance from the company.
    /// Calculated in the BL.
    /// </summary>
    public double AirDistance { get; init; }

    /// <summary>
    /// Status of the order.
    /// Calculated in the BL.
    /// </summary>
    public OrderStatus Status { get; init; }

    /// <summary>
    /// Schedule status of the order.
    /// Calculated in the BL.
    /// </summary>
    public ScheduleStatus ScheduleStatus { get; init; }

    /// <summary>
    /// Remaining time until the order's delivery deadline.
    /// Calculated in the BL.
    /// </summary>
    public TimeSpan TimeLeft { get; init; }

    /// <summary>
    /// Total time spent to complete the order.
    /// Calculated in the BL.
    /// </summary>
    public TimeSpan TotalProcessingTime { get; init; }

    /// <summary>
    /// Total number of deliveries for this order.
    /// Calculated in the BL.
    /// </summary>
    public int TotalDeliveries { get; init; }

    /// <summary>
    /// Debug string generated via reflection by extension method.
    /// </summary>
    public override string ToString() => this.ToStringProperty();

}
