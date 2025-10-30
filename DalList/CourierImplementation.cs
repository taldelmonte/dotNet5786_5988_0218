
namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;

public class CourierImplementation : ICourier
{/// <summary>
    /// Creates a new courier in the system.
    /// </summary>
    /// <param name="item">A new courier object.</param>
    /// <exception cref="InvalidOperationException">Thrown if a courier with the same ID already exists.</exception>
    public void Create(Courier item)
    {
        // Check if a courier with the same ID already exists using Read
        if (Read(item.Id) != null)
            throw new InvalidOperationException($"Courier with ID {item.Id} already exists.");

        // Add the courier reference to the list (no need to copy)
        DataSource.Couriers.Add(item);
    }

    /// <summary>
    /// Deletes a courier by ID.
    /// </summary>
    /// <param name="id">The courier ID to delete.</param>
    /// <exception cref="KeyNotFoundException">Thrown if the courier is not found.</exception>
    public void Delete(int id)
    {
        // Use Read to find the courier
        var courier = Read(id);
        if (courier == null)
            throw new KeyNotFoundException($"Courier with ID {id} does not exist.");

        // Remove using the reference
        DataSource.Couriers.Remove(courier);
    }

    /// <summary>
    /// Deletes all couriers from the list.
    /// </summary>
    public void DeleteAll()
    {
        DataSource.Couriers.Clear();
    }

    /// <summary>
    /// Reads a single courier by ID.
    /// </summary>
    /// <param name="id">The requested courier ID.</param>
    /// <returns>A courier object if found, otherwise null.</returns>
    public Courier? Read(int id)
    {
        return DataSource.Couriers.FirstOrDefault(c => c.Id == id);
    }

    /// <summary>
    /// Reads all couriers in the list.
    /// </summary>
    /// <returns>A new list of all existing couriers.</returns>
    public List<Courier> ReadAll()
    {
        return new List<Courier>(DataSource.Couriers);
    }

    /// <summary>
    /// Updates an existing courier's details.
    /// </summary>
    /// <param name="item">An updated courier object.</param>
    /// <exception cref="KeyNotFoundException">Thrown if the courier is not found.</exception>
    public void Update(Courier item)
    {
        // Check if courier exists using Read
        if (Read(item.Id) == null)
            throw new KeyNotFoundException($"Courier with ID {item.Id} does not exist.");

        // Delete the old courier
        Delete(item.Id);

        // Create the updated courier
        Create(item);
    }
}
