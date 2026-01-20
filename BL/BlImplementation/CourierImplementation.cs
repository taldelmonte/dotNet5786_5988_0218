

namespace BlImplementation;
using BlApi;
using BO;
using Helpers;
using System.Collections.Generic;


internal class CourierImplementation : ICourier
{
    public void AddCourier(int requesterId, Courier newCourier)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        // Call the helper function that handles the creation and validation of the courier
        CourierManager.CreateCourier(requesterId, newCourier);
    }

    public void DeleteCourier(int requesterId, int courierId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        CourierManager.DeleteCourier(requesterId, courierId);
    }

    public async Task<BO.Courier> GetCourier(int requesterId, int courierId)
    {
        return await CourierManager.GetCourier(requesterId, courierId);
    }

    public IEnumerable<CourierInList> GetCouriers(int requesterId, bool? isActive = null, CourierSortBy? sortBy = null)
    {
        return CourierManager.GetCouriersList(requesterId, isActive, sortBy);
    }

    public UserRole Login(int requesterId, string password)
    {
        return CourierManager.LoginHelper(requesterId, password);
    }

    public void UpdateCourier(int requesterId, Courier courier)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        CourierManager.UpdateCourier(requesterId, courier);
    }

    #region Stage 5
    public void AddObserver(Action listObserver) =>
        CourierManager.Observers.AddListObserver(listObserver); //stage 5

    public void AddObserver(int id, Action observer) =>
        CourierManager.Observers.AddObserver(id, observer); //stage 5

    public void RemoveObserver(Action listObserver) =>
        CourierManager.Observers.RemoveListObserver(listObserver); //stage 5

    public void RemoveObserver(int id, Action observer) =>
        CourierManager.Observers.RemoveObserver(id, observer); //stage 5
    #endregion
}
