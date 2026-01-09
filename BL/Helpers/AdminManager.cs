//using BO;
using BO;
using DalApi;
using System.Runtime.CompilerServices;
using Helpers;

namespace Helpers;

/// <summary>
/// Internal BL manager for all Application's Configuration Variables and Clock logic policies
/// </summary>
internal static class AdminManager //stage 4
{
    #region Stage 4-7
    private static readonly DalApi.IDal s_dal = DalApi.Factory.Get; //stage 4

    /// <summary>
    /// Property for providing current application's clock value for any BL class that may need it
    /// </summary>
    internal static DateTime Now { get => s_dal.Config.Clock; } //stage 4

    internal static event Action? ConfigUpdatedObservers; //stage 5 - for config update observers
    internal static event Action? ClockUpdatedObservers; //stage 5 - for clock update observers

    private static Task? _periodicTask = null; //stage 7

    /// <summary>
    /// Method to update application's clock from any BL class as may be required
    /// </summary>
    /// <param name="newClock">updated clock value</param>
    internal static void UpdateClock(DateTime newClock) //stage 4-7
    {
        var oldClock = s_dal.Config.Clock; //stage 4
        s_dal.Config.Clock = newClock; //stage 4

        //Add calls here to any logic method that should be called periodically,
        //after each clock update
        //for example, Periodic students' updates:
        // - Go through all students to update properties that are affected by the clock update
        // - (students become not active after 5 years etc.)

        //TO_DO: //stage 4
        //StudentManager.PeriodicStudentsUpdates(oldClock, newClock); //stage 4. to be removed in stage 7 and replaced as below
        //...
        // This method needs to be implemented in CourierManager (see next step)
        CourierManager.UpdateInactiveCouriers(oldClock, newClock);

        //TO_DO: //stage 7
        //if (_periodicTask is null || _periodicTask.IsCompleted) //stage 7
        //    _periodicTask = Task.Run(() => StudentManager.PeriodicStudentsUpdates(oldClock, newClock));
        //...

        //Calling all the observers of clock update
        ClockUpdatedObservers?.Invoke(); //prepared for stage 5
    }

    /// <summary>
    /// Method for providing current configuration variables values for any BL class that may need it
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    internal static BO.Config GetConfig() //stage 4
    => new BO.Config()
    {
        //TO_DO: //stage 4
        //add an assignment for each configuration property
        //...
        FullAddress = s_dal.Config.FullAddress,
        Latitude = s_dal.Config.Latitude,
        Longitude = s_dal.Config.Longitude,
        MaxRange = s_dal.Config.MaxRange,
        MaxDeliveryTime = s_dal.Config.MaxDeliveryTime,
        RiskRange = s_dal.Config.RiskRange,
        InactivityRange = s_dal.Config.InactivityRange,
        AdminID = s_dal.Config.AdminID,
        AverageSpeedCar = s_dal.Config.AverageSpeedCar,
        AverageSpeedMotorcycle = s_dal.Config.AverageSpeedMotorcycle,
        AverageSpeedBicycle = s_dal.Config.AverageSpeedBicycle,
        AverageSpeedWalking = s_dal.Config.AverageSpeedWalking,
        AdminPassword = s_dal.Config.AdminPassword,
    };

    /// <summary>
    /// Method for setting current configuration variables values for any BL class that may need it
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    internal static void SetConfig(BO.Config configuration) //stage 4
    {
        bool configChanged = false; // stage 5

        if (s_dal.Config.MaxRange != configuration.MaxRange) //stage 4
        {
            s_dal.Config.MaxRange = configuration.MaxRange;
            configChanged = true;
        }
        //TO_DO: //stage 4
        //add a condition+assignment for each configuration property
        //...

        //// Ensure the address is not empty or null
        //if (string.IsNullOrWhiteSpace(configuration.FullAddress))
        //{
        //    throw new BO.BlValidationException("Company address cannot be empty.");
        //}

        // Retrieve the currently stored address from DAL (handle null as empty string)
        string currentStoredAddress = s_dal.Config.FullAddress ?? "";

        // Check if the address has actually changed
        if (currentStoredAddress != configuration.FullAddress)
        {
            if (string.IsNullOrWhiteSpace(configuration.FullAddress)) 
            {
                s_dal.Config.FullAddress = ""; // Or "" depending on your DAL definition
                s_dal.Config.Latitude = 0;       // Reset coordinates
                s_dal.Config.Longitude = 0;      // Reset coordinates
                configChanged = true;
            }

            else
            { 
                // Attempt to fetch new coordinates (Geocoding) via the Helper class
                var coords = Helpers.DeliveryManager.GetCoordinates(configuration.FullAddress);

                // If Geocoding fails (returns null), the address is invalid or not found on the map.
                // We MUST throw an exception to prevent saving an address without coordinates.
                if (coords == null)
                {
                    throw new BO.BlValidationException($"The address '{configuration.FullAddress}' was not found on the map. Cannot save without valid coordinates.");
                }


                s_dal.Config.FullAddress = configuration.FullAddress;
                s_dal.Config.Latitude = configuration.Latitude;
                s_dal.Config.Longitude = configuration.Longitude;
                configChanged = true;
            }
        }

        // MaxDeliveryTime
        if (s_dal.Config.MaxDeliveryTime != configuration.MaxDeliveryTime)
            s_dal.Config.MaxDeliveryTime = configuration.MaxDeliveryTime;

        // RiskRange
        if (s_dal.Config.RiskRange != configuration.RiskRange)
            s_dal.Config.RiskRange = configuration.RiskRange;

        // InactivityRange
        if (s_dal.Config.InactivityRange != configuration.InactivityRange)
            s_dal.Config.InactivityRange = configuration.InactivityRange;

        if (s_dal.Config.AverageSpeedCar != configuration.AverageSpeedCar)
        {
            s_dal.Config.AverageSpeedCar = configuration.AverageSpeedCar;
            configChanged = true;
        }
        if (s_dal.Config.AverageSpeedMotorcycle != configuration.AverageSpeedMotorcycle)
        {
            s_dal.Config.AverageSpeedMotorcycle = configuration.AverageSpeedMotorcycle;
            configChanged = true;
        }
        if (s_dal.Config.AverageSpeedBicycle != configuration.AverageSpeedBicycle)
        {
            s_dal.Config.AverageSpeedBicycle = configuration.AverageSpeedBicycle;
            configChanged = true;
        }
        if (s_dal.Config.AverageSpeedWalking != configuration.AverageSpeedWalking)
        {
            s_dal.Config.AverageSpeedWalking = configuration.AverageSpeedWalking;
            configChanged = true;
        }

        if (s_dal.Config.AdminID != configuration.AdminID)
        {
            s_dal.Config.AdminID = configuration.AdminID;
            configChanged = true;
        }
        if (s_dal.Config.AdminPassword != configuration.AdminPassword)
        {
            Tools.TestStrongPassword(configuration.AdminPassword);
            s_dal.Config.AdminPassword = Tools.hashPassword(configuration.AdminPassword); // to ensure password is valid
            configChanged = true;
        }

        //Calling all the observers of configuration update
        if (configChanged) // stage 5
            ConfigUpdatedObservers?.Invoke(); // stage 5
    }

    internal static void ResetDB() //stage 4-7
    {
        lock (BlMutex) //stage 7
        {
            s_dal.ResetDB(); //stage 4
            AdminManager.UpdateClock(AdminManager.Now); //stage 5 - needed since we want the label on Pl to be updated
            //AdminManager.SetConfig(AdminManager.GetConfig()); //
            ConfigUpdatedObservers?.Invoke();
        }
    }

    internal static void InitializeDB() //stage 4-7
    {
        lock (BlMutex) //stage 7
        {
            DalTest.Initialization.Do(); //stage 4
            AdminManager.UpdateClock(AdminManager.Now);  //stage 5 - needed since we want the label on Pl to be updated           
                                                         //AdminManager.SetConfig(AdminManager.GetConfig()); //
            ConfigUpdatedObservers?.Invoke();



        }
    }

    #endregion Stage 4-7

    #region Stage 7 base

    /// <summary>    
    /// Mutex to use from BL methods to get mutual exclusion while the simulator is running
    /// </summary>
    internal static readonly object BlMutex = new(); // BlMutex = s_dal; // This field is actually the same as s_dal - it is defined for readability of locks
    /// <summary>
    /// The thread of the simulator
    /// </summary>
    private static volatile Thread? s_thread;
    /// <summary>
    /// The Interval for clock updating
    /// in minutes by second (default value is 1, will be set on Start())    
    /// </summary>
    private static int s_interval = 1;
    /// <summary>
    /// The flag that signs whether simulator is running
    /// 
    private static volatile bool s_stop = false;

    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7                                                 
    public static void ThrowOnSimulatorIsRunning()
    {
        if (s_thread is not null)
            throw new BlInvalidOperationException("Cannot perform the operation since Simulator is running");
    }

    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7                                                 
    internal static void Start(int interval)
    {
        if (s_thread is null)
        {
            s_interval = interval;
            s_stop = false;
            s_thread = new(clockRunner) { Name = "ClockRunner" };
            s_thread.Start();
        }
    }

    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7                                                 
    internal static void Stop()
    {
        if (s_thread is not null)
        {
            s_stop = true;
            s_thread.Interrupt(); //awake a sleeping thread
            s_thread.Name = "ClockRunner stopped";
            s_thread = null;
        }
    }

    private static Task? _simulateTask = null;

    private static void clockRunner()
    {
        while (!s_stop)
        {
            UpdateClock(Now.AddMinutes(s_interval));

            ////TO_DO: //stage 7
            ////Add calls here to any logic simulation that was required in stage 7
            ////for example: course registration simulation
            //if (_simulateTask is null || _simulateTask.IsCompleted)//stage 7
            //    _simulateTask = Task.Run(() => StudentManager.SimulateCourseRegistrationAndGrade());

            ////etc...

            try
            {
                Thread.Sleep(1000); // 1 second
            }
            catch (ThreadInterruptedException) { }
        }
    }

    #endregion Stage 7 base
}
