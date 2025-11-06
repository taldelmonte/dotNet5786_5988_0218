namespace Dal;
using DalApi;

// Main DAL implementation using in-memory lists
sealed public class DalList : IDal
{
    // Provides access to configuration data
    public IConfig Config { get; } = new ConfigImplementation();

    // Provides access to courier data operations
    public ICourier Courier { get; } = new CourierImplementation();

    // Provides access to delivery data operations
    public IDelivery Delivery { get; } = new DeliveryImplementation();

    // Provides access to order data operations
    public IOrder Order { get; } = new OrderImplementation();

    // Resets all data in the system (used mainly for testing)
    public void ResetDB()
    {
        Config.Reset();
        Courier.DeleteAll();
        Delivery.DeleteAll();
        Order.DeleteAll();

    }
}
