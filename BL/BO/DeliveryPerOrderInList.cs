

namespace BO;
using Helpers;

/// <summary>
/// Represents a single delivery in a list of deliveries for an order.
/// Read-only entity for display in the manager's screen.
/// </summary>
public class DeliveryPerOrderInList
{
    /// <summary>
    /// Delivery ID.
    /// Not shown in the UI.
    /// Source: DO.Delivery
    /// </summary>
    public int DeliveryId { get; init; }

    /// <summary>
    /// Courier ID.
    /// Nullable if no courier assigned yet.
    /// Source: DO.Delivery
    /// </summary>
    public int? CourierId { get; init; }

    /// <summary>
    /// Courier name (first + last).
    /// Source: DO.Courier
    /// </summary>
    public string CourierName { get; init; }

    /// <summary>
    /// Type of delivery.
    /// Source: DO.Delivery
    /// </summary>
    public DeliveryType DeliveryType { get; init; }

    /// <summary>
    /// Start time of delivery.
    /// Source: DO.Delivery
    /// </summary>
    public DateTime StartTime { get; init; }

    /// <summary>
    /// Delivery end type (completed, refused, etc.)
    /// Nullable if delivery not finished.
    /// Source: DO.Delivery
    /// </summary>
    public DeliveryEndType? EndType { get; init; }

    /// <summary>
    /// Delivery end time.
    /// Nullable if delivery not finished.
    /// Source: DO.Delivery
    /// </summary>
    public DateTime? EndTime { get; init; }

    /// <summary>
    /// Debug string generated via reflection by extension method.
    /// </summary>
    public override string ToString() => this.ToStringProperty();
}
