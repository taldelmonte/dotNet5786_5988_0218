

namespace BlApi;

/// <summary>
/// Logical service interface for managing orders.
/// </summary>
public interface IOrder : IObservable
{
    // Get summary counts of orders by status and schedule status
    // Parameters: requesterId - ID of the user requesting the summary
    // Returns: 2D array of integers [OrderStatus, ScheduleStatus]
    // Implementation must use LINQ GroupBy or extension methods
    int[,] GetOrdersSummary(int requesterId);

    // Get a list of orders (for order management screen)
    // Parameters:
    //   requesterId - ID of the user requesting the list
    //   filterField - nullable enum to select the property to filter by
    //   filterValue - nullable object representing the value to filter
    //   sortField - nullable enum to select the property to sort by
    // Returns: IEnumerable of BO.OrderInList
    IEnumerable<BO.OrderInList> GetOrders(int requesterId,
                                           BO.OrderInListSortBy? filterField = null,
                                           object? filterValue = null,
                                           BO.OrderInListSortBy? sortField = null);

    // Get details of a specific order
    // Parameters: requesterId - ID of the user requesting the details
    //             orderId - ID of the order
    // Returns: BO.Order object
    BO.Order GetOrder(int requesterId, int orderId);

    // Update an existing order
    // Parameters: requesterId - ID of the user requesting the update
    //             order - BO.Order object with updated data
    Task UpdateOrder(int requesterId, BO.Order order);

    // Cancel an order
    // Parameters: requesterId - ID of the user requesting the cancellation
    //             orderId - ID of the order
    void CancelOrder(int requesterId, int orderId);

    // Delete an order (only for testing, should throw exception in UI)
    void DeleteOrder(int requesterId, int orderId);

    // Add a new order
    Task AddOrder(int requesterId, BO.Order newOrder);

    // Complete delivery of an order
    // Parameters: requesterId - ID of the user requesting
    //             courierId - ID of the courier
    //             deliveryId - ID of the delivery
    //             endType -  The type of end statue
    void CompleteOrderDelivery(int requesterId, int courierId, int deliveryId, BO.DeliveryEndType endType);

    // Assign order to courier for processing
    // Parameters: requesterId - ID of the user requesting
    //             courierId - ID of the courier
    //             orderId - ID of the order
    Task AssignOrderToCourier(int requesterId, int courierId, int orderId);

    // Get closed deliveries handled by a courier
    // Parameters: requesterId - ID of the user requesting
    //             courierId - ID of the courier
    //             filterField - nullable enum to select filter property
    //             sortField - nullable enum to select sort property
    // Returns: IEnumerable of BO.ClosedDeliveryInList
    IEnumerable<BO.ClosedDeliveryInList> GetClosedDeliveries(int requesterId, int courierId,
                                                             BO.OrderType? filterField = null,
                                                             BO.ClosedDeliveryInListSortBy? sortField = null);

    // Get open orders available for courier to pick
    // Parameters: requesterId - ID of the user requesting
    //             courierId - ID of the courier
    //             filterField - nullable enum to select filter property
    //             sortField - nullable enum to select sort property
    // Returns: IEnumerable of BO.OpenOrderInList
    Task<IEnumerable<BO.OpenOrderInList>> GetOpenOrdersForCourier(int requesterId, int courierId,
                                                            BO.OrderType? filterField = null,
                                                           BO.OpenOrderInListSortBy? sortField = null);

    // Retrieves the current status of a specific order
    // Parameters: orderId - ID of the order to check
    // Returns: The current status of the order (BO.OrderStatus)
    BO.OrderStatus GetOrderStatus(int orderId);
}
