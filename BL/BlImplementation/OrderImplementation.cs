

namespace BlImplementation;
using BlApi;
using BO;
using DO;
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

    public async Task AddOrder(int requesterId, BO.Order order)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        await OrderManager.AddOrder(requesterId, order);
    }

    public async Task AssignOrderToCourier(int requesterId, int courierId, int orderId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        await OrderManager.AssignOrderToCourier(requesterId, courierId, orderId);
    }

    public void CancelOrder(int requesterId, int orderId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        OrderManager.CancelOrder(requesterId, orderId);
    }

    public void CompleteOrderDelivery(int requesterId, int courierId, int deliveryId, BO.DeliveryEndType endType)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        OrderManager.CompleteOrderDelivery(requesterId, courierId, deliveryId, endType);
    }

    public void DeleteOrder(int requesterId, int orderId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        // Delegate the call to the helper manager
        OrderManager.DeleteOrder(requesterId, orderId);
    }

    public IEnumerable<ClosedDeliveryInList> GetClosedDeliveries(int requesterId, int courierId, BO.OrderType? filterField = null, ClosedDeliveryInListSortBy? sortField = null)
    {
        return OrderManager.GetClosedDeliveries(requesterId, courierId, filterField, sortField);
    }

    public async Task<IEnumerable<BO.OpenOrderInList>> GetOpenOrdersForCourier(int requesterId, int courierId, BO.OrderType? filterField = null, OpenOrderInListSortBy? sortField = null)
    {
        return await OrderManager.GetOpenOrdersForCourier(requesterId, courierId, filterField, sortField);
    }

    public BO.Order GetOrder(int requesterId, int orderId)
    {
        return OrderManager.GetOrder(requesterId, orderId);
    }

    public IEnumerable<OrderInList> GetOrders(int requesterId, OrderInListSortBy? filterField = null, object? filterValue = null, OrderInListSortBy? sortField = null)
    {
        return OrderManager.GetOrdersList(requesterId, filterField, filterValue, sortField);
    }

    public int[,] GetOrdersSummary(int requesterId)
    {
        return OrderManager.GetOrdersSummary(requesterId);
    }

    public async Task UpdateOrder(int requesterId, BO.Order order)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        await OrderManager.UpdateOrder(requesterId, order);
    }

    #region Stage 5
    public void AddObserver(Action listObserver) =>
        OrderManager.Observers.AddListObserver(listObserver); //stage 5

    public void AddObserver(int id, Action observer) =>
        OrderManager.Observers.AddObserver(id, observer); //stage 5

    public void RemoveObserver(Action listObserver) =>
        OrderManager.Observers.RemoveListObserver(listObserver); //stage 5

    public void RemoveObserver(int id, Action observer) =>
        OrderManager.Observers.RemoveObserver(id, observer); //stage 5
    #endregion

}
