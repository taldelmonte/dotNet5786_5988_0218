using Dal;
using DalApi;
using DO;
using System.Diagnostics;

namespace DalTest
{
    internal class Program
    {
        /// ============================================================
        // 11A - Static fields for accessing DAL objects (implemented elsewhere)
        // ============================================================
        // Make sure the class names here match your implementation classes in the Dal project
        //stage 1
        //private static ICourier? s_dalCourier = new CourierImplementation();
        //private static IOrder? s_dalOrder = new OrderImplementation();
        //private static IDelivery? s_dalDelivery = new DeliveryImplementation();
        //private static IConfig? s_dalConfig = new ConfigImplementation();

        //static readonly IDal s_dal = new DalList(); //stage 2
        //static readonly IDal s_dal = new DalXml(); //stage 3
        static readonly IDal s_dal = Factory.Get;// stage 4




        // ============================================================
        // ENUMs for menus (clear and concise according to instructions)
        // ============================================================
        private enum MainOption
        {
            Exit = 0,
            EntityCourier = 1,
            EntityOrder = 2,
            EntityDelivery = 3,
            Config = 4,
            Initialize = 5,
            ShowAllData = 6,
            ResetAll = 7,
            DeleteAllEntity = 8
        }

        private enum CrudOption
        {
            Exit = 0,
            Create = 1,
            Read = 2,
            ReadAll = 3,
            Update = 4,
            Delete = 5,
            DeleteAll = 6
        }

        // ============================================================
        // Main - the main program
        // - Wraps all calls in a general try/catch (according to instructions)
        // - Displays the main menu in a loop until exit
        // ============================================================
        private static void Main()
        {
            try
            {
                bool exit = false;
                while (!exit)
                {
                    // --- Display main menu (A) according to instructions ---
                    Console.WriteLine("\n=== DAL TEST - MAIN MENU ===");
                    Console.WriteLine("0 - Exit");
                    Console.WriteLine("1 - Couriers (entity menu)");
                    Console.WriteLine("2 - Orders (entity menu)");
                    Console.WriteLine("3 - Deliveries (entity menu)");
                    Console.WriteLine("4 - Config (config menu)");
                    Console.WriteLine("5 - Initialize data (Initialization.Do)");
                    Console.WriteLine("6 - Show all data (all ReadAll)");
                    Console.WriteLine("7 - Reset database and Config (DeleteAll + Reset)");
                    Console.WriteLine("8 - Delete all of a chosen entity");
                    Console.Write("Choose option: ");

                    string? input = Console.ReadLine();

                    if (!int.TryParse(input, out int choice) || !Enum.IsDefined(typeof(MainOption), choice))
                    {
                        Console.WriteLine("Invalid option. Try again.");
                        continue;
                    }

                    MainOption option = (MainOption)choice;

                    switch (option)
                    {
                        case MainOption.Exit:
                            exit = true;
                            break;

                        // For each entity, pass the appropriate DAL and use a general helper method to show the CRUD menu
                        case MainOption.EntityCourier:
                            ShowEntityCrudMenu(s_dal!.Courier/*s_dalCourier*/, "Courier");
                            break;

                        case MainOption.EntityOrder:
                            ShowEntityCrudMenu(s_dal!.Order/*s_dalOrder*/, "Order");
                            break;

                        case MainOption.EntityDelivery:
                            ShowEntityCrudMenu(s_dal!.Delivery/*s_dalDelivery*/, "Delivery");
                            break;

                        // Dedicated menu for Config (E)
                        case MainOption.Config:
                            ShowConfigMenu();
                            break;

                        // Data initialization - calls Initialization.Do as required
                        case MainOption.Initialize:
                            Initialization.Do();
                            Console.WriteLine("Initialization completed.");
                            break;

                        // Show all data - ReadAll for each entity (A)
                        case MainOption.ShowAllData:
                            ShowAllData();
                            break;

                        // Full reset - DeleteAll for each entity + Reset config (A)
                        case MainOption.ResetAll:
                            /*s_dalCourier!*/s_dal!.Courier.DeleteAll();
                            /*s_dalOrder!*/  s_dal!.Order.DeleteAll();
                            /* s_dalDelivery!*/s_dal!.Delivery.DeleteAll();
                            /*s_dalConfig!*/  s_dal!.Config.Reset();
                            Console.WriteLine("All data deleted and Config reset.");
                            break;
                        case MainOption.DeleteAllEntity:
                            DeleteAllForEntity();  // New helper method that asks which entity and performs DeleteAll on the appropriate DAL
                            break;

                    }
                }
            }
            catch (Exception ex)
            {
                // Catch all exceptions originating from DAL methods
                Console.WriteLine($"Unhandled exception in program: {ex.Message}");
            }
        }

        // ============================================================
        // ShowEntityCrudMenu - General helper method to display CRUD menu for any entity
        // - Receives 'dal' dynamically (of the appropriate interface type) and the entity name
        // - Follows section 11D rules: all CRUD operations covered, exceptions caught
        // ============================================================
        private static void ShowEntityCrudMenu<T>(ICrud<T> dal, string entityName) where T: class
        {
            // Check that a valid DAL object was passed
            if (dal == null) throw new DalNullReferenceException($"{entityName} DAL object cannot be null!");

            bool exit = false;
            while (!exit)
            {
                Console.WriteLine($"\n--- {entityName} MENU ---");
                Console.WriteLine("0 - Back to main menu");
                Console.WriteLine("1 - Create");
                Console.WriteLine("2 - Read (by ID)");
                Console.WriteLine("3 - ReadAll");
                Console.WriteLine("4 - Update");
                Console.WriteLine("5 - Delete (by ID)");
                Console.WriteLine("6 - DeleteAll");
                Console.Write("Choose option: ");

                string? input = Console.ReadLine();
                if (!int.TryParse(input, out int choice) || !Enum.IsDefined(typeof(CrudOption), choice))
                {
                    Console.WriteLine("Invalid choice.");
                    continue;
                }

                CrudOption option = (CrudOption)choice;

                try
                {
                    switch (option)
                    {
                        case CrudOption.Exit:
                            exit = true;
                            break;
                        case CrudOption.Create:
                            // Call a single helper function for Create (C)
                            CreateEntity<T>(dal, entityName);
                            break;
                        case CrudOption.Read:
                            // Call a single helper function for Read (D)
                            ReadEntity<T>(dal, entityName);
                            break;
                        case CrudOption.ReadAll:
                            ReadAllEntities<T>(dal, entityName);
                            break;
                        case CrudOption.Update:
                            UpdateEntity<T>(dal, entityName);
                            break;
                        case CrudOption.Delete:
                            DeleteEntity<T>(dal, entityName);
                            break;
                        case CrudOption.DeleteAll:
                            dal.DeleteAll();
                            Console.WriteLine($"{entityName}: DeleteAll executed.");
                            break;
                    }
                }
                
                catch (Exception ex)
                {
                    // Any exception thrown from DAL calls is caught here and printed
                    Console.WriteLine($"Exception: {ex.Message}");
                }
            }
        }

        // ============================================================
        // CreateEntity - General helper method to create an entity (C)
        // - Implements only input reading and DAL Create call
        // - Does not perform validation except for TryParse where necessary
        // ============================================================
        private static void CreateEntity<T>(ICrud<T> dal, string entityName) where T : class
        {
            switch (entityName)
            {
                case "Courier":
                    // For Courier: as described, the ID is national ID (non-running) -> ask user for ID
                    Console.Write("Enter ID (Teudat Zehut, numbers only): ");
                    string? idStr = Console.ReadLine();
                    if (!int.TryParse(idStr, out int courierId)) throw new DalFormatException("Invalid Courier ID format.");

                    Console.Write("Enter Full Name: ");
                    string? fullName = Console.ReadLine();

                    Console.Write("Enter Phone (10 digits, start 0): ");
                    string? phone = Console.ReadLine();

                    Console.Write("Enter Email: ");
                    string? email = Console.ReadLine();

                    Console.Write("Enter Password: ");
                    string? password = Console.ReadLine();

                    Console.Write("Is Active? (true/false): ");
                    string? isActiveStr = Console.ReadLine();
                    bool isActive = bool.TryParse(isActiveStr, out bool tmpActive) ? tmpActive : true;

                    Console.Write("Max delivery distance in km (leave blank for null): ");
                    string? maxDistStr = Console.ReadLine();
                    double? maxDist = null;
                    if (!string.IsNullOrWhiteSpace(maxDistStr))
                    {
                        if (double.TryParse(maxDistStr, out double md)) maxDist = md;
                        else throw new DalFormatException("Max distance format for Courier invalid.");
                    }

                    Console.Write("Delivery type (Car/Motorcycle/Bicycle/Walking): ");
                    string? dtype = Console.ReadLine();
                    DeliveryType dType = DeliveryType.Car;
                    if (!string.IsNullOrWhiteSpace(dtype))
                        dType = Enum.Parse<DeliveryType>(dtype, true);

                    // StartWorkDate - set according to Config Clock
                    DateTime startWorkDate = /*s_dalConfig!*/s_dal!.Config.Clock;

                    // Build the Courier object (PDS fields as defined)
                    Courier courier = new Courier
                    {
                        Id = courierId,
                        FullName = fullName ?? "",
                        Phone = phone ?? "",
                        Email = email ?? "",
                        Password = password ?? "",
                        IsActive = isActive,
                        DeliveryType = dType,
                        StartWorkDate = startWorkDate,
                        MaxDeliveryDistance = maxDist

                    };

                    // Call DAL only (no validation)
                    ((ICrud<Courier>)dal).Create(courier);
                    Console.WriteLine("Courier created.");
                    break;

                case "Order":
                    // For Order: order ID is running, unlike Courier -> send Id=0 to DAL which will manage the number
                    Console.Write("Enter OrderType (e.g., standard): ");
                    string? ot = Console.ReadLine();
                    OrderType oType = OrderType.standard;
                    if (!string.IsNullOrWhiteSpace(ot)) oType = Enum.Parse<OrderType>(ot, true);

                    Console.Write("Enter Description (leave blank allowed): ");
                    string? desc = Console.ReadLine();

                    Console.Write("Enter Full Address: ");
                    string? addr = Console.ReadLine();

                    Console.Write("Enter Latitude (double): ");
                    if (!double.TryParse(Console.ReadLine(), out double lat)) throw new DalFormatException("Order Latitude invalid.");

                    Console.Write("Enter Longitude (double): ");
                    if (!double.TryParse(Console.ReadLine(), out double lon)) throw new DalFormatException("Order Longitude invalid.");

                    Console.Write("Enter Customer Name: ");
                    string? custName = Console.ReadLine();

                    Console.Write("Enter Customer Phone: ");
                    string? custPhone = Console.ReadLine();

                    Console.Write("Enter Weight/Volume (leave blank for null): ");
                    string? wvStr = Console.ReadLine();
                    double? wv = null;
                    if (!string.IsNullOrWhiteSpace(wvStr))
                    {
                        if (double.TryParse(wvStr, out double tmpW)) wv = tmpW;
                        else throw new DalFormatException("Order Weight/Volume invalid.");
                    }

                    // OrderDate - set according to Config Clock
                    DateTime orderDate = /*s_dalConfig!*/s_dal!.Config.Clock;

                    // Build the Order and send to DAL with Id=0 (running ID generated in DAL)
                    Order order = new Order
                    {
                        Id = 0,
                        OrderType = oType,
                        FullAddress = addr ?? "",
                        Latitude = lat,
                        Longitude = lon,
                        CustomerName = custName ?? "",
                        CustomerPhone = custPhone ?? "",
                        OrderDate = orderDate,
                        Description = string.IsNullOrWhiteSpace(desc) ? null : desc,
                        WeightVolume = wv
                    };

                    ((ICrud<Order>)dal).Create(order);
                    Console.WriteLine("Order created.");
                    break;

                case "Delivery":
                    // Manual check: ask only for OrderID and CourierID
                    Console.Write("Enter Order ID to assign: ");
                    if (!int.TryParse(Console.ReadLine(), out int ordId)) throw new DalFormatException("Order ID invalid.");

                    Console.Write("Enter Courier ID to assign: ");
                    if (!int.TryParse(Console.ReadLine(), out int courId)) throw new DalFormatException("Courier ID invalid.");

                    // Set DeliveryType according to chosen Courier
                    var courierObj = /*s_dalCourier!*/s_dal!.Courier.Read(courId);
                    if (courierObj == null) throw new DalDoesNotExistException($"Courier with ID {courId} not found.");
                    DeliveryType delType = courierObj.DeliveryType;

                    // StartTime according to Clock
                    DateTime startTime = /*s_dalConfig!*/s_dal!.Config.Clock;

                    Console.Write("Enter Actual Distance (leave blank for null): ");
                    string? actDistStr = Console.ReadLine();
                    double? actDist = null;
                    if (!string.IsNullOrWhiteSpace(actDistStr))
                    {
                        if (double.TryParse(actDistStr, out double tmpd)) actDist = tmpd;
                        else throw new DalFormatException("Delivery Actual distance invalid.");
                    }

                    // DeliveryEndType - can remain null
                    Console.Write("Enter DeliveryEndType (Delivered/Refused/Cancelled/NotAtHome/Failed) or leave blank for null: ");
                    string? endTypeStr = Console.ReadLine();
                    DeliveryEndType? endType = null;
                    if (!string.IsNullOrWhiteSpace(endTypeStr))
                        endType = Enum.Parse<DeliveryEndType>(endTypeStr, true);

                    DateTime? endTime = null;
                    if (endType != null)
                    {
                        Console.Write("Enter EndTime (dd/MM/yyyy HH:mm) or leave blank to set relative to now: ");
                        string? et = Console.ReadLine();
                        if (!string.IsNullOrWhiteSpace(et))
                        {
                            if (!DateTime.TryParse(et, out DateTime parsed)) throw new DalFormatException("Delivery EndTime invalid.");
                            endTime = parsed;
                        }
                        else
                        {
                            endTime = startTime.AddHours(1); // Default: 1 hour after start
                        }
                    }

                    Delivery delivery = new Delivery
                    {
                        Id = 0, // Running ID
                        OrderID = ordId,
                        CourierID = courId,
                        DeliveryType = delType,
                        StartTime = startTime,
                        ActualDistance = actDist,
                        DeliveryEndType = endType,
                        EndTime = endTime
                    };

                    ((ICrud<Delivery>)dal).Create(delivery);
                    Console.WriteLine("Delivery created.");
                    break;

                default:
                    throw new DalInvalidOperationException($"Unknown entity: {entityName}");
            }
        }

        // ============================================================
        // ReadEntity - Request an object by ID (D)
        // - Read ID, call DAL Read, and print
        // ============================================================
        private static void ReadEntity<T>(ICrud<T> dal, string entityName) where T: class
        {
            Console.Write("Enter ID to read: ");
            if (!int.TryParse(Console.ReadLine(), out int id)) throw new DalFormatException($"{entityName} ID invalid.");

            var obj = dal.Read(id);
            if (obj == null)
                Console.WriteLine($"{entityName} with ID {id} not found.");
            else
                Console.WriteLine(obj); // Use automatic ToString of the DO
        }

        // ============================================================
        // ReadAllEntities - Read all objects of a type and display them
        // ============================================================
        private static void ReadAllEntities<T>(ICrud<T> dal, string entityName) where T : class
        {
            var list = dal.ReadAll();
            // According to instructions, use foreach only
            foreach (var item in list)
            {
                Console.WriteLine(item);
            }
        }

        // ============================================================
        // UpdateEntity - Update an existing object
        // - Get ID, fetch object from DAL, print it, read new values (can leave empty),
        //   then send the updated object to dal.Update(...)
        // ============================================================
        private static void UpdateEntity<T>(ICrud<T> dal, string entityName) where T : class
        {
            Console.Write("Enter ID to update: ");
            if (!int.TryParse(Console.ReadLine(), out int id)) throw new DalFormatException($"{entityName} ID invalid.");

            var obj = dal.Read(id);
            if (obj == null)
            {
                Console.WriteLine($"{entityName} with ID {id} not found.");
                return;
            }

            Console.WriteLine("Current object:");
            Console.WriteLine(obj);

            switch (entityName)
            {
                case "Courier":
                    Console.Write("New FullName (leave empty to keep): ");
                    string? newName = Console.ReadLine();

                    Console.Write("New Phone (leave empty to keep): ");
                    string? newPhone = Console.ReadLine();

                    Console.Write("New Email (leave empty to keep): ");
                    string? newEmail = Console.ReadLine();

                    Console.Write("New Password (leave empty to keep): ");
                    string? newPw = Console.ReadLine();

                    // Create a new copy with new values or keep existing ones
                    Courier courierObj = (Courier)(object)obj;
                    var updatedCourier = courierObj with
                    {
                        FullName = string.IsNullOrWhiteSpace(newName) ? courierObj.FullName : newName,
                        Phone = string.IsNullOrWhiteSpace(newPhone) ? courierObj.Phone : newPhone,
                        Email = string.IsNullOrWhiteSpace(newEmail) ? courierObj.Email : newEmail,
                        Password = string.IsNullOrWhiteSpace(newPw) ? courierObj.Password : newPw
                    };

                    ((ICrud<Courier>)dal).Update(updatedCourier);
                    Console.WriteLine("Courier updated.");
                    break;

                case "Order":
                    Console.Write("New Description (leave empty to keep): ");
                    string? nd = Console.ReadLine();

                    Console.Write("New FullAddress (leave empty to keep): ");
                    string? na = Console.ReadLine();

                    Console.Write("New CustomerName (leave empty to keep): ");
                    string? cn = Console.ReadLine();

                    Order orderObj= (Order)(object)obj;
                    var updatedOrder = orderObj with
                    {
                        Description = string.IsNullOrWhiteSpace(nd) ? orderObj.Description : nd,
                        FullAddress = string.IsNullOrWhiteSpace(na) ? orderObj.FullAddress : na,
                        CustomerName = string.IsNullOrWhiteSpace(cn) ? orderObj.CustomerName : cn
                    };

                    ((ICrud<Order>)dal).Update(updatedOrder);
                    Console.WriteLine("Order updated.");
                    break;

                case "Delivery":
                    Console.Write("New ActualDistance (leave empty to keep): ");
                    string? ndist = Console.ReadLine();

                    Console.Write("New DeliveryEndType (leave empty to keep or 'null'): ");
                    string? net = Console.ReadLine();

                    Console.Write("New EndTime (dd/MM/yyyy HH:mm) (leave empty to keep): ");
                    string? netime = Console.ReadLine();

                    Delivery deliveryObj= (Delivery)(object)obj;
                    var updatedDelivery = deliveryObj with 
                    {
                        ActualDistance = string.IsNullOrWhiteSpace(ndist) ? deliveryObj.ActualDistance : double.Parse(ndist),
                        DeliveryEndType = string.IsNullOrWhiteSpace(net)
                            ? deliveryObj.DeliveryEndType
                            : net.Equals("null", StringComparison.OrdinalIgnoreCase) ? null : Enum.Parse<DeliveryEndType>(net, true),
                        EndTime = string.IsNullOrWhiteSpace(netime) ? deliveryObj.EndTime : DateTime.Parse(netime)
                    };

                    ((ICrud<Delivery>)dal).Update(updatedDelivery);
                    Console.WriteLine("Delivery updated.");
                    break;

                default:
                    throw new DalInvalidOperationException($"Unknown entity: {entityName}");
            }
        }


        // ============================================================
        // DeleteEntity - Delete object by ID
        // ============================================================
        private static void DeleteEntity<T>(ICrud<T> dal, string entityName) where T : class
        {
            Console.Write("Enter ID to delete: ");
            if (!int.TryParse(Console.ReadLine(), out int id)) throw new DalFormatException($"{entityName} ID invalid.");

            dal.Delete(id); // Will catch exception if not exists according to DAL rules
            Console.WriteLine($"{entityName} with ID {id} deleted.");
        }

        // ============================================================
        // DeleteAllForEntity - Helper method to perform DeleteAll for a chosen entity
        // ============================================================
        private static void DeleteAllForEntity()
        {
            Console.WriteLine("\nChoose entity to DeleteAll:");
            Console.WriteLine("1 - Courier");
            Console.WriteLine("2 - Order");
            Console.WriteLine("3 - Delivery");
            Console.Write("Choice: ");

            string? input = Console.ReadLine();
            if (!int.TryParse(input, out int choice)) { Console.WriteLine("Invalid choice."); return; }

            switch (choice)
            {
                case 1:
                    /*s_dalCourier!*/ s_dal!.Courier.DeleteAll();
                    Console.WriteLine("All Couriers deleted.");
                    break;
                case 2:
                    /*s_dalOrder!*/s_dal!.Order.DeleteAll();
                    Console.WriteLine("All Orders deleted.");
                    break;
                case 3:
                    /*s_dalDelivery!*/s_dal!.Delivery.DeleteAll();
                    Console.WriteLine("All Deliveries deleted.");
                    break;
                default:
                    Console.WriteLine("Invalid entity choice.");
                    break;
            }
        }


        // ============================================================
        // ShowConfigMenu - Dedicated menu for Config entity (E)
        // - Actions: show Clock, advance minute/hour, set new value, show/change other config variables, Reset
        // ============================================================
        private static void ShowConfigMenu()
        {
            if (/*s_dalConfig*/s_dal!.Config == null) throw new DalNullReferenceException("Config DAL cannot be null!");

            bool exit = false;
            while (!exit)
            {
                Console.WriteLine("\n--- Config Menu ---");
                Console.WriteLine("0 - Back");
                Console.WriteLine("1 - Show Clock");
                Console.WriteLine("2 - Advance Clock by 1 minute");
                Console.WriteLine("3 - Advance Clock by 1 hour");
                Console.WriteLine("4 - Set Clock (enter date/time)");
                Console.WriteLine("5 - Show MaxRange");
                Console.WriteLine("6 - Set MaxRange (km)");
                Console.WriteLine("7 - Reset Config to defaults");
                Console.Write("Choose option: ");

                string? input = Console.ReadLine();
                if (!int.TryParse(input, out int choice))
                {
                    Console.WriteLine("Invalid choice.");
                    continue;
                }

                try
                {
                    switch (choice)
                    {
                        case 0:
                            exit = true;
                            break;
                        case 1:
                            Console.WriteLine($"Clock: {/*s_dalConfig*/s_dal!.Config.Clock}");
                            break;
                        case 2:
                            /*s_dalConfig*/s_dal!.Config.Clock = /*s_dalConfig*/s_dal!.Config.Clock.AddMinutes(1);
                            Console.WriteLine($"Clock advanced: {/*s_dalConfig*/s_dal!.Config.Clock}");
                            break;
                        case 3:
                            /*s_dalConfig*/s_dal!.Config.Clock = /*s_dalConfig*/s_dal!.Config.Clock.AddHours(1);
                            Console.WriteLine($"Clock advanced: {/*s_dalConfig*/s_dal!.Config.Clock}");
                            break;
                        case 4:
                            Console.Write("Enter new date/time (dd/MM/yyyy HH:mm): ");
                            string? dateStr = Console.ReadLine();
                            if (!DateTime.TryParseExact(
                                    dateStr,
                                    "dd/MM/yyyy HH:mm",
                                    System.Globalization.CultureInfo.InvariantCulture,
                                    System.Globalization.DateTimeStyles.None,
                                    out DateTime newDt))
                                throw new DalFormatException("Date/time invalid.");
                            /*s_dalConfig*/s_dal!.Config.Clock = newDt;
                            Console.WriteLine($"Clock set to: {/*s_dalConfig*/s_dal!.Config.Clock}");
                            break;
                        case 5:
                            Console.WriteLine($"MaxRange: {/*s_dalConfig*/s_dal!.Config.MaxRange}");
                            break;
                        case 6:
                            Console.Write("Enter MaxRange in km (integer): ");
                            if (!int.TryParse(Console.ReadLine(), out int mr)) throw new DalFormatException("MaxRange invalid.");
                            /*s_dalConfig*/s_dal!.Config.MaxRange = mr;
                            Console.WriteLine($"MaxRange set to: {/*s_dalConfig*/s_dal!.Config.MaxRange} km");
                            break;
                        case 7:
                            /*s_dalConfig*/s_dal!.Config.Reset();
                            Console.WriteLine("Config reset to defaults.");
                            break;
                        default:
                            Console.WriteLine("Invalid choice.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Exception in Config menu: {ex.Message}");
                }
            }
        }

        // ============================================================
        // ShowAllData - Display all data in the database (all ReadAll for all entities)
        // - Uses foreach to iterate through lists
        // ============================================================
        private static void ShowAllData()
        {
            Console.WriteLine("\n=== All Couriers ===");
            foreach (var c in /*s_dalCourier!*/s_dal!.Courier.ReadAll()) Console.WriteLine(c);

            Console.WriteLine("\n=== All Orders ===");
            foreach (var o in /*s_dalOrder!*/s_dal!.Order.ReadAll()) Console.WriteLine(o);

            Console.WriteLine("\n=== All Deliveries ===");
            foreach (var d in /*s_dalDelivery!*/s_dal!.Delivery.ReadAll()) Console.WriteLine(d);
        }
    }
}

