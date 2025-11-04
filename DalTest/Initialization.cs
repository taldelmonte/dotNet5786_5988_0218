
namespace DalTest;
using DalApi;
using DO;


public static class Initialization
{
    private static IConfig? s_dalConfig;
    private static ICourier? s_dalCourier;
    private static IDelivery? s_dalDelivery;
    private static IOrder? s_dalOrder;


    private static readonly Random s_rand = new();



    // ================================
    // Initialization of Couriers
    // ================================
    private static void createCouriers()
    {
        string[] courierNames = { "Dani Levy", "Eli Amar", "Yair Cohen", "Ariela Levin", "Dina Klein", "Shira Israelof" };
        string[] emails = { "dani@gmail.com", "eli@gmail.com", "yair@gmail.com", "ariela@gmail.com", "dina@gmail.com", "shira@gmail.com" };
        string[] passwords = { "pass123", "123pass", "qwerty", "abcdef", "password1", "secret" };
        DeliveryType[] deliveryTypes = { DeliveryType.Car, DeliveryType.Motorcycle, DeliveryType.Bicycle, DeliveryType.Walking };

        for (int i = 0; i < courierNames.Length; i++)
        {
            int id;
            do
            {
                id = s_rand.Next(200000000, 400000000); // realistic ID
            }
            while (s_dalCourier!.Read(id) != null); // check if already exists




            // Random boolean for IsActive
            bool isActive = s_rand.Next(0, 2) == 0; // 50% chance true or false

            // Random maximum delivery distance between 5 and 25 km
            double maxDistance = s_rand.NextDouble() * 20 + 5;

            // Random delivery type
            DeliveryType deliveryType = deliveryTypes[s_rand.Next(deliveryTypes.Length)];

            // Define the start point 5 years back, on January 1st
            DateTime start = new DateTime(s_dalConfig!.Clock.Year - 5, 1, 1);

            // Calculate the range in days between the start date and the system clock
            int range = (s_dalConfig.Clock - start).Days;

            // Generate a random start date within the range
            DateTime startWorkDate = start.AddDays(s_rand.Next(range));



            // Create the courier object

            Courier c = new Courier
            (
                Id: id,
                FullName: courierNames[i],
                Phone: $"05{s_rand.Next(10000000, 99999999)}", // random phone
                Email: emails[i],
                Password: passwords[i],
                IsActive: isActive, // random boolean
                MaxDeliveryDistance: maxDistance,
                DeliveryType: deliveryType,
                StartWorkDate: startWorkDate // random start date in the past 5 years
            );

            s_dalCourier.Create(c);
        }
    }
        


        // ================================
        // Initialization of Orders
        // ================================
private static void createOrders()
    {
        string[] addresses = { "Tel Aviv", "Jerusalem", "Haifa", "Be'er Sheva", "Ramat Gan" };
        string[] customerNames = { "Dani Levy", "Eli Amar", "Yair Cohen", "Ariela Levin", "Dina Klein" };

        for (int i = 0; i < addresses.Length; i++)
        {
            // Random order type
            OrderType type = (OrderType)s_rand.Next(Enum.GetValues(typeof(OrderType)).Length);

            // Random weight/volume between 0.5 and 10.0
            double? weight = s_rand.NextDouble() * 9.5 + 0.5;

            // Random order date in the past year using system clock
            DateTime start = new DateTime(s_dalConfig!.Clock.Year - 1, 1, 1);
            int range = (s_dalConfig.Clock - start).Days;
            DateTime orderDate = start.AddDays(s_rand.Next(range));

            // Create order object with ID = 0, it will be set internally by DAL
            Order o = new Order
            (
                Id: 0,
                OrderType: type,
                Description: $"Order for {customerNames[i]}",
                FullAddress: addresses[i],
                Latitude: s_rand.NextDouble() * 180 - 90,   // realistic latitude
                Longitude: s_rand.NextDouble() * 360 - 180, // realistic longitude
                CustomerName: customerNames[i],
                CustomerPhone: $"05{s_rand.Next(10000000, 99999999)}",
                WeightVolume: weight,
                OrderDate: orderDate
            );

            // Add the order via the DAL layer
            s_dalOrder!.Create(o);
        }
    }

    // ================================
    // Initialization of Deliveries
    // ================================
    private static void createDeliverys()
    {
        // Options for delivery end types (can be Completed, Canceled, or null)
        DeliveryEndType?[] endTypes = { DeliveryEndType.Delivered, DeliveryEndType.Refused, DeliveryEndType.Cancelled, DeliveryEndType.NotAtHome, DeliveryEndType.Failed, null };

        // Retrieve existing lists of Orders and Couriers
        var orders = s_dalOrder!.ReadAll();
        var couriers = s_dalCourier!.ReadAll();

        // If there are no orders or couriers, there is nothing to create
        if (orders.Count == 0 || couriers.Count == 0)
            return;

        foreach (var order in orders)
        {
            // Select a random courier
            var courier = couriers[s_rand.Next(couriers.Count)];

            // Set delivery type according to the courier's type
            DeliveryType deliveryType = courier.DeliveryType;

            // Random start time for delivery after the order date
            DateTime start = order.OrderDate;
            int maxDaysAfterOrder = 10; // up to 10 days after the order
            DateTime startTime = start.AddDays(s_rand.Next(maxDaysAfterOrder));

            // Actual distance traveled (km):
            // If the courier has a maximum distance limit -> choose a random distance smaller or equal to the limit.
            // If the courier has no limit (null) -> choose a realistic random distance up to 200 km.
            double? actualDistance = courier.MaxDeliveryDistance == null
                ? s_rand.NextDouble() * 199 + 1      // random between 1–200 km
                : s_rand.NextDouble() * courier.MaxDeliveryDistance.Value + 1; // random smaller or equal than personal max


            // Randomly choose a delivery end type (can be null)
            DeliveryEndType? endType = endTypes[s_rand.Next(endTypes.Length)];

            // Set end time only if there is an end type
            DateTime? endTime = endType != null ? startTime.AddHours(s_rand.Next(1, 5)) : null;

            // Create the delivery object
            Delivery d = new Delivery
            (
                Id: 0,               // ID will be assigned internally by DAL
                OrderID: order.Id,
                CourierID: courier.Id,
                DeliveryType: deliveryType,
                StartTime: startTime,
                ActualDistance: actualDistance,
                DeliveryEndType: endType,
                EndTime: endTime
            );

            // Add the delivery using the DAL layer
            s_dalDelivery!.Create(d);
        }
    }

    public static void Do(IConfig? dalConfig, ICourier? dalCourier, IDelivery? dalDelivery, IOrder? dalOrder)
    {
        // Validate and assign all DAL interfaces
        s_dalConfig = dalConfig ?? throw new NullReferenceException("IConfig object cannot be null!");
        s_dalCourier = dalCourier ?? throw new NullReferenceException("ICourier object cannot be null!");
        s_dalDelivery = dalDelivery ?? throw new NullReferenceException("IDelivery object cannot be null!");
        s_dalOrder = dalOrder ?? throw new NullReferenceException("IOrder object cannot be null!");

        Console.WriteLine("Resetting configuration and clearing all existing data");

        // Reset configuration and clear all DAL lists
        s_dalConfig.Reset();
        s_dalCourier.DeleteAll();
        s_dalDelivery.DeleteAll();
        s_dalOrder.DeleteAll();

        Console.WriteLine("Initializing Couriers");
        createCouriers();

        Console.WriteLine("Initializing Orders");
        createOrders();

        Console.WriteLine("Initializing Deliveries");
        createDeliverys();

        Console.WriteLine("Initialization completed successfully!");
    }
}



