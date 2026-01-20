
namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

internal class CourierImplementation : ICourier
{/// <summary>
 /// Creates a new courier in the system.
 /// </summary>
 /// <param name="item">A new courier object.</param>
 /// <exception cref="DalAlreadyExistsException">Thrown if a courier with the same ID already exists.</exception>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Create(Courier item)
    {
        // Check if a courier with the same ID already exists using Read
        if (Read(item.Id) != null)
            throw new DalAlreadyExistsException($"Courier with ID {item.Id} already exists.");

        // Add the courier reference to the list (no need to copy)
        DataSource.Couriers.Add(item);
    }

    /// <summary>
    /// Deletes a courier by ID.
    /// </summary>
    /// <param name="id">The courier ID to delete.</param>
    /// <exception cref="DalDoesNotExistException">Thrown if the courier is not found.</exception>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Delete(int id)
    {
        // Use Read to find the courier
        var courier = Read(id);
        if (courier == null)
            throw new DalDoesNotExistException($"Courier with ID {id} does not exist.");

        // Remove using the reference
        DataSource.Couriers.Remove(courier);
    }

    /// <summary>
    /// Deletes all couriers from the list.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void DeleteAll()
    {
        DataSource.Couriers.Clear();
    }

    /// <summary>
    /// Reads a single courier by ID.
    /// </summary>
    /// <param name="id">The requested courier ID.</param>
    /// <returns>A courier object if found, otherwise null.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public Courier? Read(int id)
    {
        return DataSource.Couriers.FirstOrDefault(c => c.Id == id);
    }

    /// <summary>
    /// Retrieves the first courier from the list that matches the specified filter condition.
    /// </summary>
    /// <param name="filter">A delegate (function) defining the condition to match.</param>
    /// <returns>The first courier matching the condition, or null if no match is found.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public Courier? Read(Func<Courier, bool> filter)
    {
        return DataSource.Couriers.FirstOrDefault(filter);
    }

    /// <summary>
    /// Reads all couriers in the list.
    /// </summary>
    /// <returns>A new list of all existing couriers.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public IEnumerable<Courier> ReadAll(Func<Courier, bool>? filter = null) //stage 2
    => filter == null
       ? DataSource.Couriers.Select(item => item)
       : DataSource.Couriers.Where(filter);


    /// <summary>
    /// Updates an existing courier's details.
    /// </summary>
    /// <param name="item">An updated courier object.</param>
    /// <exception cref="DalDoesNotExistException">Thrown if the courier is not found.</exception>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Update(Courier item)
    {
        // Check if courier exists using Read
        if (Read(item.Id) == null)
            throw new DalDoesNotExistException($"Courier with ID {item.Id} does not exist.");

        // Delete the old courier
        Delete(item.Id);

        // Create the updated courier
        Create(item);
    }
}
