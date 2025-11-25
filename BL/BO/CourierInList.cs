

namespace BO;
using Helpers;

/// <summary>
/// Represents a courier in a list view.
/// Read-only entity for displaying courier details in the manager's screen.
/// </summary>
public class CourierInList
{
    /// <summary>
    /// Courier ID.
    /// Source: DO.Courier
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Full name (first and last).
    /// Source: DO.Courier
    /// </summary>
    public string Name { get; init; } 

    /// <summary>
    /// Whether the courier is active.
    /// Source: DO.Courier
    /// </summary>
    public bool IsActive { get; init; }

    /// <summary>
    /// Delivery type of the courier.
    /// Source: DO.Courier
    /// </summary>
    public DeliveryType DeliveryType { get; init; }

    /// <summary>
    /// Start date of work at the company.
    /// Source: DO.Courier
    /// </summary>
    public DateTime StartWorkDate { get; init; }

    /// <summary>
    /// Total orders delivered on time by the courier.
    /// Computed in the business logic layer.
    /// </summary>
    public int TotalDeliveredOnTime { get; init; }

    /// <summary>
    /// Total orders delivered late by the courier.
    /// Computed in the business logic layer.
    /// </summary>
    public int TotalDeliveredLate { get; init; }

    /// <summary>
    /// ID of the order currently in progress by the courier, if any.
    /// Null if no ongoing delivery exists.
    /// </summary>
    public int? OrderInProgressId { get; init; }

    /// <summary>
    /// ToString override for debugging purposes.
    /// Uses reflection-based extension method.
    /// </summary>
    public override string ToString() => this.ToStringProperty();

}
