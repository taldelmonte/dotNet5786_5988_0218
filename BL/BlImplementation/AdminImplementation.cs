
namespace BlImplementation;
using BlApi;
using BO;
using Helpers;
using System;

internal class AdminImplementation : IAdmin
{

    public void ForwardClock(TimeUnit unit)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        DateTime newClock = unit switch
        {
            TimeUnit.Minute => AdminManager.Now.AddMinutes(1),
            TimeUnit.Hour => AdminManager.Now.AddHours(1),
            TimeUnit.Day => AdminManager.Now.AddDays(1),
            TimeUnit.Month => AdminManager.Now.AddMonths(1),
            TimeUnit.Year => AdminManager.Now.AddYears(1),
            _ => AdminManager.Now
        };

        AdminManager.UpdateClock(newClock);
    }

    public DateTime GetClock()
    {
        return AdminManager.Now;
    }

    public Config GetConfig()
    {
        return AdminManager.GetConfig();
    }

    public void InitializeDB()
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        AdminManager.InitializeDB();
    }

    public void ResetDB()
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        AdminManager.ResetDB();
    }

    public async Task SetConfig(Config config)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7

        await AdminManager.SetConfig(config);
    }

    #region Stage 5
    public void AddClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers += clockObserver;
    public void RemoveClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers -= clockObserver;
    public void AddConfigObserver(Action configObserver) =>
   AdminManager.ConfigUpdatedObservers += configObserver;
    public void RemoveConfigObserver(Action configObserver) =>
    AdminManager.ConfigUpdatedObservers -= configObserver;
    #endregion Stage 5

    #region Stage 7

    public void StartSimulator(int interval)  //stage 7
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        AdminManager.Start(interval); //stage 7
    }
    public void StopSimulator()
    => AdminManager.Stop(); //stage 7

    #endregion Stage 7

}
