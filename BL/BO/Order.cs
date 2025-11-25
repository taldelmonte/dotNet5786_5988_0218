
namespace BO;
using Helpers;

/// <summary>
/// Logical entity representing an order, including customer and delivery details.
/// </summary>
public class Order
{
    /// <summary>
    /// Order ID.
    /// View-only property.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Type of order.
    /// Managed by admin.
    /// </summary>
    public OrderType Type { get; set; }

    /// <summary>
    /// Text description.
    /// Nullable, can be set by admin.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Full address of the order.
    /// </summary>
    public string Address { get; set; } 

    /// <summary>
    /// Latitude coordinate.
    /// Automatically updated by BL based on address.
    /// </summary>
    public double Latitude { get; init; }

    /// <summary>
    /// Longitude coordinate.
    /// Automatically updated by BL based on address.
    /// </summary>
    public double Longitude { get; init; }

    /// <summary>
    /// Air distance from company.
    /// Calculated in BL.
    /// </summary>
    public double AirDistance { get; init; }

    /// <summary>
    /// Full name of the customer.
    /// </summary>
    public string CustomerName { get; set; }

    /// <summary>
    /// Customer phone number.
    /// </summary>
    public string CustomerPhone { get; set; }

    /// <summary>
    /// Additional attributes like weight, volume, fragility, etc.
    /// </summary>
    public string? Attributes { get; set; }

    /// <summary>
    /// Time the order was opened.
    /// </summary>
    public DateTime OpenTime { get; init; }

    /// <summary>
    /// Expected delivery time.
    /// Nullable; calculated by BL.
    /// </summary>
    public DateTime? ExpectedDeliveryTime { get; init; }

    /// <summary>
    /// Maximum delivery time.
    /// Calculated by BL.
    /// </summary>
    public DateTime MaxDeliveryTime { get; init; }

    /// <summary>
    /// Current order status.
    /// Calculated by BL.
    /// </summary>
    public OrderStatus Status { get; init; }

    /// <summary>
    /// Schedule status (on time / in risk / late).
    /// Calculated by BL.
    /// </summary>
    public ScheduleStatus ScheduleStatus { get; init; }

    /// <summary>
    /// Remaining time until order completion.
    /// Calculated by BL.
    /// </summary>
    public TimeSpan RemainingTime { get; init; }

    /// <summary>
    /// List of deliveries associated with this order.
    /// Nullable if no deliveries exist yet.
    /// </summary>
    public List<DeliveryPerOrderInList>? Deliveries { get; init; }

    /// <summary>
    /// Debug string generated via reflection by extension method.
    /// </summary>
    public override string ToString() => this.ToStringProperty();
}
