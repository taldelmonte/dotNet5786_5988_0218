

namespace BlImplementation;
using BlApi;
using BO;
using Helpers;
using System.Collections.Generic;

internal class OrderImplementation : IOrder
{
    /// <summary>
    /// Gets the status of an order by its ID.
    /// This is a BL helper that calls OrderManager.
    /// </summary>
    /// <param name="orderId">ID of the order</param>
    /// <returns>Current order status</returns>
    public BO.OrderStatus GetOrderStatus(int orderId)
    {
        // Forward the call to the OrderManager static helper
        return OrderManager.GetOrderStatus(orderId);
    }

    public void AddOrder(int requesterId, Order newOrder)
    {
        throw new NotImplementedException();
    }

    public void AssignOrderToCourier(int requesterId, int courierId, int orderId)
    {
        throw new NotImplementedException();
    }

    public void CancelOrder(int requesterId, int orderId)
    {
        throw new NotImplementedException();
    }

    public void CompleteOrderDelivery(int requesterId, int courierId, int deliveryId)
    {
        throw new NotImplementedException();
    }

    public void DeleteOrder(int requesterId, int orderId)
    {
        throw new NotImplementedException();
    }

    public IEnumerable<ClosedDeliveryInList> GetClosedDeliveries(int requesterId, int courierId, OrderType? filterField = null, ClosedDeliveryInListSortBy? sortField = null)
    {
        throw new NotImplementedException();
    }

    public IEnumerable<OpenOrderInList> GetOpenOrdersForCourier(int requesterId, int courierId, OrderType? filterField = null, OpenOrderInListSortBy? sortField = null)
    {
        throw new NotImplementedException();
    }

    public Order GetOrder(int requesterId, int orderId)
    {
        throw new NotImplementedException();
    }

    public IEnumerable<OrderInList> GetOrders(int requesterId, OrderInListSortBy? filterField = null, object? filterValue = null, OrderInListSortBy? sortField = null)
    {
        throw new NotImplementedException();
    }

    public int[,] GetOrdersSummary(int requesterId)
    {
        throw new NotImplementedException();
    }

    public void UpdateOrder(int requesterId, Order order)
    {
        throw new NotImplementedException();
    }
}
