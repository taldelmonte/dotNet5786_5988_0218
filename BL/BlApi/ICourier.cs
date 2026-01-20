

namespace BlApi;

public interface ICourier : IObservable
{  // Login to the system
   // Parameters: username and password
   // Returns: the role of the user (Admin or Courier)
   // Throws an exception if the user does not exist or password is incorrect
    BO.UserRole Login(int username, string password);
    
    // Get a list of couriers
    // Parameters:
    //   requesterId - ID of the user requesting the list
    //   isActive - nullable boolean to filter active/inactive couriers
    //   sortBy - nullable enum to choose sorting criteria
    // Returns: IEnumerable of BO.CourierInList
    IEnumerable<BO.CourierInList> GetCouriers(int requesterId, bool? isActive = null, BO.CourierSortBy? sortBy = null);

    // Get details of a specific courier
    // Parameters:
    //   requesterId - ID of the user requesting the details
    //   courierId - ID of the courier
    // Returns: BO.Courier object with all courier details
    Task<BO.Courier> GetCourier(int requesterId, int courierId);

    // Update an existing courier
    // Parameters:
    //   requesterId - ID of the user requesting the update
    //   courier - the BO.Courier object containing updated data
    // No return value
    void UpdateCourier(int requesterId, BO.Courier courier);

    // Delete a courier
    // Parameters:
    //   requesterId - ID of the user requesting deletion
    //   courierId - ID of the courier to delete
    // Throws exception if the courier cannot be deleted (e.g., currently handling orders)
    void DeleteCourier(int requesterId, int courierId);

    // Add a new courier
    // Parameters:
    //   requesterId - ID of the user requesting the addition
    //   newCourier - BO.Courier object representing the new courier
    void AddCourier(int requesterId, BO.Courier newCourier);

}
