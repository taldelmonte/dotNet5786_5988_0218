namespace DalApi;

// Main Data Access Layer interface
public interface IDal
{
    // Provides access to configuration data
    IConfig Config { get; }
    
    // Provides access to courier-related data operations
     ICourier Courier { get; }
   
    // Provides access to delivery-related data operations
    IDelivery Delivery { get; }

    // Provides access to order-related data operations
    IOrder Order { get; }

    // Resets the entire database to its initial state
    void ResetDB();

}
