
namespace BO;
using Helpers;


/// <summary>
/// Logical entity representing a courier, including personal details
/// and additional computed/display information.
/// </summary>
public class Courier
{
    /// <summary>
    /// Courier ID.
    /// Mandatory.
    /// Assigned only during creation.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Full name (first + last).
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Mobile phone number.
    /// </summary>
    public string Phone { get; set; }

    /// <summary>
    /// Email address.
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Courier password.
    /// This property exists only if the security extension is implemented.
    /// </summary>
    public string Password { get; set; }

    /// <summary>
    /// Indicates whether the courier is active.
    /// Managed by the administrator only.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Maximum delivery distance for this courier.
    /// Nullable.
    /// </summary>
    public double? MaxDistance { get; set; }

    /// <summary>
    /// Delivery type performed by the courier.
    /// Enum defined in BL's Enums.cs.
    /// </summary>
    public DeliveryType DeliveryType { get; set; }

    /// <summary>
    /// Date the courier started working in the company.
    /// View-only property.
    /// </summary>
    public DateTime StartWorkingDate { get; init; }

    /// <summary>
    /// Total number of deliveries completed on time.
    /// Calculated in the BL.
    /// </summary>
    public int DeliveredOnTime { get; init; }

    /// <summary>
    /// Total number of deliveries completed late.
    /// Calculated in the BL.
    /// </summary>
    public int DeliveredLate { get; init; }

    /// <summary>
    /// The order currently handled by the courier, if any.
    /// Null when no order is in progress.
    /// </summary>
    public OrderInProgress? CurrentOrder { get; init; }

    /// <summary>
    /// Debug string generated via reflection by extension method.
    /// </summary>
    public override string ToString() => this.ToStringProperty();
}
