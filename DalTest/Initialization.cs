
namespace DalTest;
using DalApi;
using DO;
using System.Security.Cryptography;
using System.Text;

public static class Initialization
{
    //stage 1
    //private static IConfig? s_dalConfig;
    //private static ICourier? s_dalCourier;
    //private static IDelivery? s_dalDelivery;
    //private static IOrder? s_dalOrder;

    private static IDal? s_dal; //stage 2


    private static readonly Random s_rand = new();



    // ================================
    // Initialization of Couriers
    // ================================
    private static void createCouriers()
    {
        string[] courierNames =
        {
        "Dani Levy", "Eli Amar", "Yair Cohen", "Ariela Levin", "Dina Klein",
        "Shira Israelof", "Omer Shaked", "Noa Bar", "Itay Mor", "Lior Regev",
        "Maya Ben Haim", "Ronen Azulay", "Gilad Peretz", "Yasmin Tal", "Ben Shani",
        "Roni Adler", "Eden Moyal", "Yoav Levi", "Tal Mor", "Nadav Ezra"
        };
        string[] emails = courierNames
        .Select(n => n.ToLower().Replace(" ", "") + "@gmail.com")
        .ToArray();
        string[] passwords =
        {
        "Pass123!", "Pass123!", "Qwerty!1", "Abcdef1!", "Password1!", "Secret1!", "Abcd1234!",
        "Letmein1!", "Secure1!", "12345678A!", "Mypass1!", "Test1234!", "Hello123!",
        "User2024!", "Pass4321!", "Code9999!", "Keylock1!", "Trustme1!", "Pass007!", "Agent47!"
        };
        DeliveryType[] deliveryTypes = { DeliveryType.Car, DeliveryType.Motorcycle, DeliveryType.Bicycle, DeliveryType.Walking };

        foreach (var courierName in courierNames)
        {
            int id;
            do
            {
                id = s_rand.Next(200000000, 400000000); // realistic ID
            }
            while (s_dal!.Courier.Read(id) != null); // check if already exists

            // 80% of couriers are active, 20% not active
            bool isActive = s_rand.Next(100) < 85;

            // Random delivery type (equal probability)
            DeliveryType deliveryType = deliveryTypes[s_rand.Next(deliveryTypes.Length)];

            // Max delivery distance depends on type
            double? maxDistance = deliveryType switch
            {
                DeliveryType.Walking => s_rand.NextDouble() * 2.5 + 0.5,   // 0.5–3 km
                DeliveryType.Bicycle => s_rand.NextDouble() * 6 + 2,       // 2–8 km
                DeliveryType.Motorcycle => s_rand.NextDouble() * 15 + 5,   // 5–20 km
                DeliveryType.Car => s_rand.NextDouble() *
                                    (s_dal!.Config.MaxRange - 10) + 10,     // 10–MaxRange km
                _ => s_rand.NextDouble() * s_dal!.Config.MaxRange
            };


            // Define the start point 5 years back, on January 1st
            DateTime start = new DateTime(s_dal!.Config.Clock.Year - 2, 1, 1);

            // Calculate the range in days between the start date and the system clock
            int range = (s_dal!.Config.Clock - start).Days;

            // Generate a random start date within the range
            DateTime startWorkDate = start.AddDays(s_rand.Next(range));


            // Find index of the current courierName to get corresponding email and password
            int index = Array.IndexOf(courierNames, courierName);

            string encryptedPassword = hashPassword(passwords[index]);

            // Create the courier object
            Courier c = new Courier
            (
                Id: id,
                FullName: courierNames[index],
                Phone: $"05{s_rand.Next(10000000, 99999999)}", // random phone
                Email: emails[index],
                Password: encryptedPassword,
                IsActive: isActive, // random boolean
                MaxDeliveryDistance: maxDistance,
                DeliveryType: deliveryType,
                StartWorkDate: startWorkDate // random start date in the past 5 years
            );

            s_dal!.Courier.Create(c);
        }
    }

    // List of addresses - accessible to all functions in this class
    private static readonly (string Address, double Lat, double Lon, double AirDistanceManual, double DriveDistance, double WalkDistance)[] nearbyAddresses =
    {
    ("HaMasger St 10, Tel Aviv-Yafo, Israel", 32.062937, 34.781312, 0.0, 0.0, 0.0),
    ("Menachem Begin Rd 121, Tel Aviv-Yafo, Israel", 32.070388, 34.792217, 1.50, 2.1, 1.8),
    ("Yigal Alon St 65, Tel Aviv-Yafo, Israel", 32.072799, 34.791570, 1.69, 2.5, 2.0),
    ("HaRakevet St 58, Tel Aviv-Yafo, Israel", 32.060211, 34.784548, 0.44, 0.8, 0.6),
    ("Derech Hashalom 5, Givatayim, Israel", 32.070091, 34.807432, 2.52, 3.5, 3.2),
    ("Ayalon Mall, Givatayim, Israel", 32.072233, 34.811459, 3.01, 4.4, 4.0),
    ("Rothschild Blvd 22, Tel Aviv-Yafo, Israel", 32.063445, 34.772229, 0.89, 1.3, 1.1),
    ("Dizengoff Center, Tel Aviv-Yafo, Israel", 32.075781, 34.774222, 1.76, 2.8, 2.2),
    ("Azrieli Center, Tel Aviv-Yafo, Israel", 32.074049, 34.792819, 1.69, 2.3, 2.0),
    ("Tel Aviv HaHagana Railway Station, Tel Aviv-Yafo, Israel", 32.054388, 34.784588, 1.01, 1.4, 1.2)
};

    // ================================
    // Initialization of Orders
    // ================================
    private static void createOrders()
    {
        if (s_dal!.Config.FullAddress == null ||
            s_dal.Config.Latitude == null ||
            s_dal.Config.Longitude == null)
        {
            return;
        }
        string[] firstNames = { "Dani", "Eli", "Yair", "Ariela", "Dina", "Noa", "Tamar", "Ronen", "Lior", "Shir", "Rami", "Tal", "Omer", "Michal", "Gal" };
        string[] lastNames = { "Levy", "Amar", "Cohen", "Levin", "Klein", "Bar", "Shahar", "Katz", "Mor", "Rosen", "Hazan", "Ben-David", "Peretz", "Gabay", "Aviv" };

        int totalOrders = 50;
        foreach (var _ in Enumerable.Range(0, totalOrders))
        {
            var addr = nearbyAddresses[s_rand.Next(nearbyAddresses.Length)];

            string customerName = $"{firstNames[s_rand.Next(firstNames.Length)]} {lastNames[s_rand.Next(lastNames.Length)]}";

            double airDistance = CalculateAirDistance(
             s_dal!.Config.Latitude!.Value, s_dal!.Config.Longitude!.Value,
             addr.Lat, addr.Lon);

            // Random order type
            OrderType type = (OrderType)s_rand.Next(Enum.GetValues(typeof(OrderType)).Length);

            // Random weight/volume between 0.5 and 10.0
            double? weight = s_rand.NextDouble() * 9.5 + 0.5;

            // Random order date in the past year using system clock
            DateTime start = s_dal!.Config.Clock.AddDays(-45);
            int range = (s_dal!.Config.Clock - start).Days;
            DateTime orderDate = start
                            .AddDays(s_rand.Next(range))
                            .AddHours(s_rand.Next(0, 24))   
                            .AddMinutes(s_rand.Next(0, 60));
            // Create order object with ID = 0, it will be set internally by DAL
            Order o = new Order
            (
                Id: 0,
                OrderType: type,
                Description: $"Delivery for {customerName}, approx. {airDistance:F1} km away",
                FullAddress: addr.Address,
                Latitude: addr.Lat,
                Longitude: addr.Lon,
                CustomerName: customerName,
                CustomerPhone: $"05{s_rand.Next(10000000, 99999999)}",
                WeightVolume: weight,
                OrderDate: orderDate
            );

            // Add the order via the DAL layer
            s_dal!.Order.Create(o);
        }
    }
    private static double CalculateAirDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // ק"מ
        double dLat = (lat2 - lat1) * Math.PI / 180.0;
        double dLon = (lon2 - lon1) * Math.PI / 180.0;

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(lat1 * Math.PI / 180.0) *
                   Math.Cos(lat2 * Math.PI / 180.0) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    /*
    // ================================
    // Initialization of Deliveries
    // ================================
    private static void createDeliverys()
     {
         // Options for delivery end types (can be Completed, Canceled, or null)
         DeliveryEndType?[] endTypes = { DeliveryEndType.Delivered, DeliveryEndType.Refused, DeliveryEndType.Cancelled, DeliveryEndType.NotAtHome, DeliveryEndType.Failed, null };

         // Retrieve existing lists of Orders and Couriers
         var orders = s_dalOrder!.ReadAll().ToList(); // Copy to allow removal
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
    */

    // ================================
    // Initialization of Deliveries
    // ================================
    private static void createDeliverys()
    {
        // Options for delivery end types (can be Completed, Canceled, or null)
        DeliveryEndType?[] endTypes = { DeliveryEndType.Delivered, DeliveryEndType.Refused, DeliveryEndType.Cancelled, DeliveryEndType.NotAtHome, DeliveryEndType.Failed };

        // Retrieve existing lists of Orders and Couriers
        var orders = s_dal!.Order.ReadAll().ToList(); // Copy to allow removal
        var couriers = s_dal!.Courier.ReadAll().ToList();

        // If there are no orders or couriers, there is nothing to create
        if (orders.Count == 0 || couriers.Count == 0)
            return;


        // ============================
        // Division by order status type
        // ============================
        int totalOrders = orders.Count;
        int closedCount = 20;    // Closed status (delivered/refused/cancelled)

        List<Order> toRemove = new(); // Temporary list for safe removal at the end
        int i = 0;
        foreach (var order in orders)
        {
            // Choose status for the order
            DeliveryEndType? endType = null;
            if (i < closedCount)
            {
                // Closed orders - select a random end type
                endType = endTypes[s_rand.Next(endTypes.Length)];
            }

            var addrEntry = nearbyAddresses.FirstOrDefault(a => a.Address == order.FullAddress);
            if (addrEntry.Equals(default((string, double, double, double, double, double))))
                continue; // The order's address is not found in the database -> skip to next order


            // Shuffle couriers order to randomize allocation attempts
            var shuffledCouriers = couriers.OrderBy(c => s_rand.Next()).ToList();

            Courier? selectedCourier = null;
            double? selectedActualDistance = null;
            DeliveryType? selectedDeliveryType = null;

            foreach (var candidate in shuffledCouriers)
            {

                if (endType == null && !candidate.IsActive)
                {
                    continue; 
                }

                var candType = candidate.DeliveryType;

                // - Car/Motorcycle => DriveDistance (index: DriveDistance)
                // - Bicycle/Walking => WalkDistance (index: WalkDistance)
                double candActualDistance;
                if (candType == DeliveryType.Bicycle || candType == DeliveryType.Walking)
                {
                    // WalkDistance is the last field in your array
                    candActualDistance = addrEntry.WalkDistance;
                }
                else
                {
                    // Car or Motorcycle => DriveDistance (middle field)
                    candActualDistance = addrEntry.DriveDistance;
                }

                if (candidate.MaxDeliveryDistance != null && candActualDistance <= candidate.MaxDeliveryDistance!.Value)
                {
                    // Found a suitable courier — select and stop searching
                    selectedCourier = candidate;
                    selectedActualDistance = candActualDistance;
                    selectedDeliveryType = candType;
                    break;
                }
            }
            if (selectedCourier == null)
                continue;


            // Random start time for delivery after the order date
            DateTime startTime;

            // יצירת זמן אקראי כדי להוסיף גיוון
            TimeSpan randomOffset = new TimeSpan(s_rand.Next(0, 5), s_rand.Next(0, 60), 0); // בין 0 ל-5 שעות ודקות אקראיות

            if (s_rand.Next(100) < 40) // 40% מהמשלוחים יהיו מהשבוע האחרון
            {
                startTime = s_dal.Config.Clock
                    .AddDays(-s_rand.Next(1, 5))
                    .Add(randomOffset);
            }
            else
            {
                startTime = order.OrderDate
                    .AddDays(s_rand.Next(1, 10))
                    .Add(randomOffset);
            }

            // הגנה: אם הרנדום יצא לפני זמן יצירת ההזמנה, נקדם אותו
            if (startTime < order.OrderDate)
                startTime = order.OrderDate.AddHours(2);
            // Set end time only if there is an end type
            DateTime? endTime = endType != null ? startTime.AddHours(s_rand.Next(1, 5)) : null;


            // Create the delivery object
            Delivery d = new Delivery
            (
                Id: 0,               // ID will be assigned internally by DAL
                OrderID: order.Id,
                CourierID: selectedCourier.Id,
                DeliveryType: selectedDeliveryType!.Value,
                StartTime: startTime,
                ActualDistance: selectedActualDistance,
                DeliveryEndType: endType,
                EndTime: endTime
            );

            // Add the delivery using the DAL layer
            s_dal!.Delivery.Create(d);

            // If the order is closed — add it to the removal list
            if (endType != null)
                toRemove.Add(order);

            i++;
        }
        // Safe removal after the loop
        foreach (var o in toRemove)
            orders.Remove(o);
    }

    /// <summary>
    /// Private helper function for password hashing (SHA256).
    /// Bonus: Encrypted storage in the database.
    /// </summary>
    internal static string hashPassword(string password)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }


    //public static void Do(IDal dal)// stage 2
    public static void Do()// stage 4

    {
        //s_dal = dal ?? throw new DalNullReferenceException("DAL object can not be null!"); // stage 2

        s_dal = DalApi.Factory.Get; //stage 4


        // Validate and assign all DAL interfaces
        //stage 1
        //s_dalConfig = dalConfig ?? throw new NullReferenceException("IConfig object cannot be null!");
        //s_dalCourier = dalCourier ?? throw new NullReferenceException("ICourier object cannot be null!");
        //s_dalDelivery = dalDelivery ?? throw new NullReferenceException("IDelivery object cannot be null!");
        //s_dalOrder = dalOrder ?? throw new NullReferenceException("IOrder object cannot be null!");

        Console.WriteLine("Resetting configuration and clearing all existing data");

        // Reset configuration and clear all DAL lists
        //stage 1
        //s_dalConfig.Reset();
        //s_dalCourier.DeleteAll();
        //s_dalDelivery.DeleteAll();
        //s_dalOrder.DeleteAll();
        s_dal.ResetDB();//stage 2

        Console.WriteLine("Initializing Couriers");
        createCouriers();

        Console.WriteLine("Initializing Orders");
        createOrders();

        Console.WriteLine("Initializing Deliveries");
        createDeliverys();

        Console.WriteLine("Initialization completed successfully!");
    }
}



