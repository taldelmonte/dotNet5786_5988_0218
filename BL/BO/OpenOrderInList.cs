

namespace BO;
using Helpers;
/// <summary>
/// Represents a single open order in a list of orders for selection by a courier.
/// Read-only entity for display in the manager's or courier's screen.
/// </summary>

public class OpenOrderInList
{
    /// <summary>
    /// Courier ID, nullable if not yet assigned.
    /// Source: DO.Order
    /// </summary>
    public int? CourierId { get; init; }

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
    /// Mandatory properties like volume, weight, fragile, etc.
    /// Source: DO.Order
    /// </summary>
    public string? Attributes { get; init; }

    /// <summary>
    /// Full address of the order.
    /// Source: DO.Order
    /// </summary>
    public string Address { get; init; }

    /// <summary>
    /// Air distance from the company.
    /// Calculated in the BL.
    /// </summary>
    public double AirDistance { get; init; }

    /// <summary>
    /// Actual distance in km to the company's location.
    /// Nullable until calculation is complete.
    /// Calculated in the BL.
    /// </summary>
    public double? ActualDistance { get; init; }

    /// <summary>
    /// Estimated time based on the type of delivery and actual distance.
    /// Nullable until distance calculation is complete.
    /// Calculated in the BL.
    /// </summary>
    public TimeSpan? ActualEstimatedTime { get; init; }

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
    /// Maximum expected delivery time.
    /// Calculated in the BL.
    /// </summary>
    public DateTime MaxDeliveryTime { get; init; }

    /// <summary>
    /// Debug string generated via reflection by extension method.
    /// </summary>
    public override string ToString() => this.ToStringProperty();

}
