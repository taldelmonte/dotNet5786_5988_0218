namespace Dal;

// Static class that stores in-memory data collections
internal static class DataSource
{
    // List of all couriers in the system
    internal static List<DO.Courier>? Couriers { get; } = new();

    // List of all deliveries in the system
    internal static List<DO.Delivery>? Deliverys { get; } = new();

    // List of all orders in the system
    internal static List<DO.Order>? Orders { get; } = new();

}
