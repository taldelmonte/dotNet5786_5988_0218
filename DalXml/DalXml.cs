using DalApi;
namespace Dal;

// Stage 3 – DAL implementation using XML storage
sealed public class DalXml : IDal
{
    // Provides access to configuration data (XML)
    public IConfig Config { get; } = new ConfigImplementation();

    // Provides access to courier data operations (XML)
    public ICourier Courier { get; } = new CourierImplementation();

    // Provides access to delivery data operations (XML)
    public IDelivery Delivery { get; } = new DeliveryImplementation();

    // Provides access to order data operations (XML)
    public IOrder Order { get; } = new OrderImplementation();

    /// <summary>
    /// Resets all data in the system (clears XML files and resets configuration)
    /// </summary>
    public void ResetDB()
    {
        // Reset configuration first
        Config.Reset();

        // Delete all data from XML files
        Courier.DeleteAll();
        Delivery.DeleteAll();
        Order.DeleteAll();
    }
}
