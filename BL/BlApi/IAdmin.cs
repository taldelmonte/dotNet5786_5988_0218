

namespace BlApi;

public interface IAdmin
{
    /// <summary>
    /// Resets the database: clears all entities and sets all configuration values to default.
    /// </summary>
    void ResetDB();

    /// <summary>
    /// Initializes the database: resets it first and then populates initial data for all entities.
    /// </summary>
    void InitializeDB();

    /// <summary>
    /// Gets the current system clock.
    /// </summary>
    /// <returns>Current DateTime of the system clock.</returns>
    DateTime GetClock();

    /// <summary>
    /// Advances the system clock by the specified time unit.
    /// </summary>
    /// <param name="unit">Time unit to advance the clock (minute, hour, day, month, year).</param>
    void ForwardClock(BO.TimeUnit unit);

    /// <summary>
    /// Gets the configuration relevant to the presentation layer.
    /// </summary>
    /// <returns>BO.Config object with the current configuration.</returns>
    BO.Config GetConfig();

    /// <summary>
    /// Sets/updates configuration values coming from the presentation layer.
    /// Only updates values that have changed since the last update.
    /// </summary>
    /// <param name="config">BO.Config object with updated configuration values.</param>
    Task SetConfig(BO.Config config);

    #region Stage 5
    void AddConfigObserver(Action configObserver); //stage 5
    void RemoveConfigObserver(Action configObserver); //stage 5
    void AddClockObserver(Action clockObserver); //stage 5
    void RemoveClockObserver(Action clockObserver); //stage 5
    #endregion Stage 5

    #region Stage 7
    void StartSimulator(int interval); //stage 7
    void StopSimulator(); //stage 7
    #endregion Stage 7
}
