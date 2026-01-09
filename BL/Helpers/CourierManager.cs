
using BlImplementation;
using BO;
using DalApi;
using DO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;


namespace Helpers
{
    internal static class CourierManager
    {
        private static IDal s_dal = Factory.Get; //stage 4
        internal static ObserverManager Observers = new(); //stage 5 


        // ----- PRIVATE HELPER METHODS -----

        // Generates an initial password for a new courier
        //private static string GenerateInitialPassword()
        //{
        //    const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        //    const string lower = "abcdefghijklmnopqrstuvwxyz";
        //    const string digits = "0123456789";
        //    const string special = "!@#$%^&*()-_=+[]{}";

        //    string allChars = upper + lower + digits + special;
        //    Random random = new Random();

        //    // Ensure at least one of each category
        //    List<char> password = new List<char>
        //    {
        //        upper[random.Next(upper.Length)],
        //        lower[random.Next(lower.Length)],
        //        digits[random.Next(digits.Length)],
        //        special[random.Next(special.Length)]
        //    };

        //    // Fill remaining positions until length >= 8 (or any rule you want)
        //    while (password.Count < 8)
        //    {
        //        password.Add(allChars[random.Next(allChars.Length)]);
        //    }

        //    // Shuffle password for randomness
        //    return new string(password.OrderBy(x => random.Next()).ToArray());
        //}

        // Checks if the provided password is strong enough
//        internal static void TestStrongPassword(string password)
//        {
//            if (string.IsNullOrEmpty(password))
//                 throw new BlValidationException("Password is required for new couriers.");


//                // Password must be at least 8 characters long, contain uppercase, lowercase, and a digit
//                const string special = "!@#$%^&*()-_=+[]{}";
//            if (password.Length < 8
//                || !password.Any(char.IsUpper)
//                || !password.Any(char.IsLower)
//                || !password.Any(char.IsDigit)
//                || !password.Any(c => special.Contains(c))
//)
//                throw new BlWeakPasswordException("Password is not strong enough.");
//        }


        internal static void TestValidId(int id)
        { 
            if (id <= 0)
                throw new BlInvalidIdException("Courier ID must be a positive number.");

            if (id > 999999999)
                throw new BlInvalidIdException("Courier ID cannot exceed 9 digits.");

            var courierId = s_dal.Courier.ReadAll(c => c.Id == id);
            if (courierId.Any())
                throw new BlAlreadyExistsException($"Courier with ID={id} already exists.");

            string idStr = id.ToString().PadLeft(9, '0');
            int sum = 0;

            for (int i = 0; i < 9; i++)
            {
                int digit = idStr[i] - '0';
                int step = digit * ((i % 2) + 1);
                sum += step > 9 ? step - 9 : step;
            }

            if (sum % 10 != 0)
                throw new BlInvalidIdException("Invalid ID number (checksum failed).");
        }
        // Validates name format (non-empty, letters and spaces only)
        internal static void TestValidName(string fullName)
        {
            if (fullName == null)
                 throw new BlValidationException("Full name is required.");
            if (string.IsNullOrWhiteSpace(fullName))
                throw new BlValidationException("Full name is required.");

            string[] parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2)
                throw new BlValidationException("Full name must contain first and last name.");

            foreach (char c in fullName)
                if (!char.IsLetter(c) && c != ' ')
                    throw new BlValidationException("Full name must contain only letters and spaces.");
        }


        // Validates phone number format (10 digits, starts with '0')
        internal static void TestValidPhone(string phone)
        {
            if (string.IsNullOrEmpty(phone))
                throw new BlValidationException("Phone number is required.");

            if (phone.Length != 10 || !phone.All(char.IsDigit) || !phone.StartsWith("0"))
                throw new BlValidationException("Phone number is invalid.");
        }

        // Validates email format
        internal static void TestValidEmail(string email)
        {
                       if (string.IsNullOrWhiteSpace(email))
                throw new BlValidationException("Email is required.");

            // Split to local part and domain part
            var parts = email.Split('@');
            if (parts.Length != 2)
                throw new BlValidationException("Invalid email structure.");

            string local = parts[0];
            string domain = parts[1];

            if (string.IsNullOrWhiteSpace(local))
                throw new BlValidationException("Email must have a user name before @.");

            // Allowed domains list
            string[] allowedDomains =
            {
                "gmail.com",
                "gmail.il",
                "hotmail.com",
                "outlook.com",
                "walla.com",
                "yahoo.com"
            };

            if (!allowedDomains.Contains(domain))
                throw new BlValidationException($"Email domain '{domain}' is not allowed.");

            // Check basic valid characters (no spaces, no illegal symbols)
            var regex = new System.Text.RegularExpressions.Regex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+$");
            if (!regex.IsMatch(email))
                throw new BlValidationException("Email contains invalid characters.");
        }
        // Validates delivery type
        internal static void TestValidDeliveryType(BO.DeliveryType deliveryType)
        {
            if (!Enum.IsDefined(typeof(BO.DeliveryType), deliveryType))
                throw new BlValidationException("Invalid delivery type.");
        }

        // Validates maximum delivery distance
        internal static void TestValidMaxDistance(double? maxDist)
        {
            if (maxDist <= 0)
                throw new BlValidationException("Max delivery distance must be a positive number.");

            if (maxDist > s_dal.Config.MaxRange)
                throw new BlValidationException($"Max delivery distance exceeds system limit: {s_dal.Config.MaxRange} km");
        }


        // ----- CRUD LOGIC -----

        // Adds a new courier to the system
        internal static void CreateCourier(int requesterId, BO.Courier boCourier)
        {
            // Check if the requester is the Admin
            // Only the Admin is authorized to add new couriers
            if (requesterId != s_dal.Config.AdminID)
                throw new BlSecurityException("Only Admin can add new couriers.");

            // Assign an initial password if not provided
           // if (string.IsNullOrEmpty(boCourier.Password))
                //boCourier.Password = GenerateInitialPassword();
               // throw new BlValidationException("Password is required for new couriers.");

            // === VALIDATION ===
            TestValidId(boCourier.Id);
            TestValidName(boCourier.Name);
            TestValidPhone(boCourier.Phone);
            TestValidEmail(boCourier.Email);
            Tools.TestStrongPassword(boCourier.Password);
            TestValidDeliveryType(boCourier.DeliveryType);
            TestValidMaxDistance(boCourier.MaxDistance);

            if (!boCourier.MaxDistance.HasValue)
            {
                boCourier.MaxDistance = s_dal.Config.MaxRange;
            }

            // Encrypt the password before storing
            boCourier.Password = Tools.hashPassword(boCourier.Password);

            // Map BO object to DO object
            var doCourier = new DO.Courier
            {
                Id = boCourier.Id,
                FullName = boCourier.Name,
                Phone = boCourier.Phone,
                Email = boCourier.Email,
                Password = boCourier.Password,
                IsActive = boCourier.IsActive,
                DeliveryType = (DO.DeliveryType)boCourier.DeliveryType,
                StartWorkDate = s_dal.Config.Clock,
                MaxDeliveryDistance = boCourier.MaxDistance,
            };

            // Add the courier to DAL and handle duplicates
            try
            {
                s_dal.Courier.Create(doCourier);
            }
            catch (DO.DalAlreadyExistsException ex)
            {
                throw new BlAlreadyExistsException($"Courier with ID={boCourier.Id} already exists", ex);

            }
            Observers.NotifyListUpdated(); //stage 5 - Update List View
        }



        /// <summary>
        /// Requests courier details.
        /// Can be used by the Admin (Manager) or by the Courier themselves.
        /// </summary>
        /// <param name="requesterId">ID of the user making the request</param>
        /// <param name="courierId">ID of the courier to retrieve</param>
        /// <returns>BO.Courier object</returns>
        internal static BO.Courier GetCourier(int requesterId, int courierId)
        {
            // 0. Security / Permission Check (Bonus Logic)
            // Only the Admin or the Courier themselves can view these details.
            if (requesterId != s_dal.Config.AdminID && requesterId != courierId)
            {
                throw new BlSecurityException("Access Denied: You do not have permission to view this courier's profile.");
            }

            // 1. Attempt to retrieve the Data Object (DO)
            DO.Courier? doCourier = s_dal.Courier.Read(courierId);
            if (doCourier == null)
            {
                throw new BlDoesNotExistException($"Courier with ID {courierId} does not exist");
            }

            // 2. Statistical calculation using LINQ (Using Let/Count as required in BL)
            // Retrieve all deliveries for this courier
            var courierDeliveries = s_dal.Delivery.ReadAll(d => d.CourierID == courierId);

            // Calculate how many were delivered on time and how many were late.
            // Logic: We check deliveries that have an EndTime (completed).
            // Note: This logic depends on having a 'calculated expected time' vs 'actual time'.
            // For now, we count based on existence, logic needs to be expanded based on specific rules.
            int deliveredOnTime = 0;
            int deliveredLate = 0;

            foreach (var delivery in courierDeliveries)
            {
                // בודקים רק משלוחים שהסתיימו בהצלחה ("סופק") ויש להם זמן סיום
                if (delivery.DeliveryEndType == DO.DeliveryEndType.Delivered && delivery.EndTime != null)
                {
                    // חייבים לשלוף את ההזמנה כדי לדעת מתי היא נוצרה ולחשב זמן אספקה מירבי
                    DO.Order? relatedOrder = s_dal.Order.Read(delivery.OrderID);

                    if (relatedOrder != null)
                    {
                        // חישוב זמן האספקה המירבי של אותה הזמנה (זמן יצירה + טווח מירבי מהקונפיגורציה)
                        // משתמשים בפונקציית העזר שכבר קיימת אצלך
                        DateTime maxTime = OrderManager.GetMaxDeliveryTime(relatedOrder.OrderDate);

                        // בדיקה: האם סיפק בזמן או באיחור?
                        if (delivery.EndTime <= maxTime)
                        {
                            deliveredOnTime++;
                        }
                        else
                        {
                            deliveredLate++;
                        }
                    }
                }
            }
                // 3. Check for an active delivery (Order in Progress) - A delivery with no EndTime
                DO.Delivery? activeDeliveryDo = courierDeliveries.FirstOrDefault(d => d.EndTime == null);
            BO.OrderInProgress? orderInProgress = null;

            if (activeDeliveryDo != null)
            {
                //Build its logical object
                DO.Order? orderDo = s_dal.Order.Read(activeDeliveryDo.OrderID);

                if (orderDo != null)
                {
                    // A. Get dynamic status from OrderManager
                    BO.OrderStatus derivedStatus = OrderManager.GetOrderStatus(orderDo.Id);
                    double airDistance = OrderManager.CalculateAirDistance(
                        orderDo.Latitude,
                        orderDo.Longitude,
                        s_dal.Config.Latitude,
                        s_dal.Config.Longitude
                        );
                    BO.ScheduleStatus ScheduleStatus = OrderManager.GetScheduleStatus(orderDo.Id);

                    double? actualDist = activeDeliveryDo.ActualDistance;

                    if (actualDist == null)
                    {
                        try
                        {
                            actualDist = DeliveryManager.GetActualDistance(
                                s_dal.Config.FullAddress,
                                orderDo.FullAddress, // משתמשים באובייקט ההזמנה שכבר יש לנו
                                 (BO.DeliveryType)activeDeliveryDo.DeliveryType);
                        }
                        catch { actualDist = null; }

                        // בדיקת כישלון ועדכון (כמו מקודם)
                        if (actualDist == null)
                        {
                            // עדכון ל"נכשל" וסגירת משלוח
                            s_dal.Delivery.Update(activeDeliveryDo with
                            {
                                DeliveryEndType = DO.DeliveryEndType.Failed,
                                EndTime = DateTime.Now
                            });

                            // יוצאים - אין משלוח להציג
                            goto EndOfFunction;
                        }
                        else
                        {
                            // הצלחה - מעדכנים את המרחק ב-DAL
                            DO.Delivery updatedDelivery = activeDeliveryDo with { ActualDistance = actualDist };
                            s_dal.Delivery.Update(updatedDelivery);
                            activeDeliveryDo = updatedDelivery;
                        }
                    }
                

                    DateTime expectedDeliveryTime = DeliveryManager.GetExpectedDeliveryTime(activeDeliveryDo.StartTime,
                        actualDist,
                       activeDeliveryDo.DeliveryType
                        );

                    DateTime maxDeliveryTime = OrderManager.GetMaxDeliveryTime(orderDo.OrderDate);

                    TimeSpan timeRemaining = OrderManager.GetTimeRemaining(maxDeliveryTime);


                    orderInProgress = new BO.OrderInProgress()                    {
                        DeliveryId = activeDeliveryDo.Id,
                        OrderId = orderDo.Id,
                        OrderType = (BO.OrderType)orderDo.OrderType,
                        Description = orderDo.Description,
                        AirDistance = airDistance,
                        Address=orderDo.FullAddress,
                        ActualDistance = actualDist,
                        CustomerName = orderDo.CustomerName,
                        CustomerPhone = orderDo.CustomerPhone,
                        OrderCreated = orderDo.OrderDate,
                        DeliveryStarted = activeDeliveryDo.StartTime,
                        ExpectedDeliveryTime = expectedDeliveryTime,
                        MaxDeliveryTime = maxDeliveryTime,
                        OrderStatus = derivedStatus,
                        ScheduleStatus = ScheduleStatus,
                        TimeRemaining = timeRemaining

                    };
                }
            }

             EndOfFunction:

            // 4. Create and return the BO object
            return new BO.Courier()
            {
                Id = doCourier.Id,
                Name = doCourier.FullName,
                Email = doCourier.Email,
                Password=doCourier.Password,
                Phone = doCourier.Phone,
                DeliveryType = (BO.DeliveryType)doCourier.DeliveryType, // Convert from DO Enum to BO Enum
                IsActive = doCourier.IsActive,
                MaxDistance = doCourier.MaxDeliveryDistance,
                StartWorkingDate = doCourier.StartWorkDate,
                DeliveredOnTime = deliveredOnTime,
                DeliveredLate = deliveredLate,
                CurrentOrder = orderInProgress

            };
        }

        /// <summary>
        /// Deletes a courier from the system.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the deletion (must be Admin).</param>
        /// <param name="courierId">The ID of the courier to delete.</param>
        internal static void DeleteCourier(int requesterId, int courierId)
        {
            // 1. Permission Check: Only the manager can delete a courier
            // We compare the requester's ID with the Admin ID stored in the configuration
            if (requesterId != s_dal.Config.AdminID)
            {
                // You might need to define BlNoPermissionException or use a generic one
                throw new BlSecurityException("Access Denied: Only an admin can delete a courier.");
            }

            // 2. Logical Check: Can the courier be deleted?
            // Condition: "Provided he is not currently handling or has never handled any order"
            // This implies that the courier's ID must not appear in the Delivery table at all.
            bool hasDeliveries = s_dal.Delivery.ReadAll(d => d.CourierID == courierId).Any();

            if (hasDeliveries)
            {
                throw new BlConstraintViolationException("Cannot delete a courier who is handling or has handled orders.");
            }

            // 3. Perform Deletion in DAL
            try
            {
                s_dal.Courier.Delete(courierId);
            }
            catch (DO.DalDoesNotExistException ex)
            {
                throw new BlDoesNotExistException($"Courier with ID {courierId} does not exist.", ex);
            }

            Observers.NotifyItemUpdated(courierId); //stage 5 - Update specific item view
            Observers.NotifyListUpdated(); //stage 5 - Update List view
        }

        internal static UserRole LoginHelper(int requesterId, string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new BlValidationException("Password cannot be empty");

            // Stage A: Check if the user is a manager
            // According to the documents, the manager's ID is stored in the configuration
            int adminId = s_dal.Config.AdminID; // Assumption: This is how the field is named in DalApi.IConfig

            if (requesterId == adminId)
            {
                // User identified as manager - now checking the password
                // Assumption: The manager's password is also stored in Config (according to the bonuses document)
                string? storedAdminPass = s_dal.Config.AdminPassword;

                // If there is no password for the manager yet (initial setup), allow entry or check against default
                if (storedAdminPass == Tools.hashPassword(password))
                {
                    return BO.UserRole.Admin;
                }
                else
                {
                    throw new BlAuthenticationException("Incorrect password for Manager");
                }
            }

            // Stage B: Check if the user is a courier
            DO.Courier? doCourier = s_dal.Courier.Read(requesterId);

            if (doCourier != null)
            {
                // 2. Check password
                string inputHash = Tools.hashPassword(password);
                if (doCourier.Password == inputHash)
                {
                    return BO.UserRole.Courier;
                }
                else
                {
                    throw new BlAuthenticationException("Incorrect password for Courier");
                }
            }
            // Stage C: If we reached here - the user was not found as a manager nor as a courier
            throw new BlAuthenticationException($"User with ID {requesterId} does not exist in the system");


        }
        ///// <summary>
        ///// Private helper function for password hashing (SHA256).
        ///// Bonus: Encrypted storage in the database.
        ///// </summary>
        //internal static string hashPassword(string password)
        //{
        //    using (SHA256 sha256 = SHA256.Create())
        //    {
        //        byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        //        StringBuilder builder = new StringBuilder();
        //        for (int i = 0; i < bytes.Length; i++)
        //        {
        //            builder.Append(bytes[i].ToString("x2"));
        //        }
        //        return builder.ToString();
        //    }
        //}

        /// <summary>
        /// Retrieves a list of couriers with optional filtering and sorting.
        /// Only accessible by the Admin.
        /// </summary>
        /// <param name="requesterId">The ID of the user making the request</param>
        /// <param name="isActive">Filter by active status (null = no filter)</param>
        /// <param name="sortBy">Sort criteria</param>
        /// <returns>Collection of CourierInList objects</returns>
        internal static IEnumerable<CourierInList> GetCouriersList(int requesterId, bool? isActive, CourierSortBy? sortBy)
        {
            // 1. Permission Check: Only Admin can view the full list
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlSecurityException("Access Denied: Only Admin can view the couriers list.");
            }

            // 2. Retrieve all couriers from DAL
            IEnumerable<DO.Courier> doCouriers = s_dal.Courier.ReadAll();

            // 3. Filter by Active status if provided
            if (isActive != null)
            {
                doCouriers = doCouriers.Where(c => c.IsActive == isActive.Value);
            }

            // Retrieve Max Delivery Time configuration once (for efficiency)
            TimeSpan maxSupplyTime = s_dal.Config.MaxDeliveryTime;

            // 4. Projection (Convert DO -> BO)
            var boCouriers = from doC in doCouriers
                                 // Get all deliveries for the current courier
                             let courierDeliveries = s_dal.Delivery.ReadAll(d => d.CourierID == doC.Id)

                             // Filter only successfully DELIVERED orders (ignore cancelled/failed)
                             // Logic: EndTime exists AND Status is 'Delivered'
                             let deliveredItems = courierDeliveries.Where(d => d.EndTime != null && d.DeliveryEndType == DO.DeliveryEndType.Delivered)

                             select new BO.CourierInList
                             {
                                 Id = doC.Id,
                                 Name = doC.FullName,
                                 IsActive = doC.IsActive,
                                 DeliveryType = (BO.DeliveryType)doC.DeliveryType,
                                 StartWorkDate = doC.StartWorkDate,

                                 // === Calculation: Total Delivered On Time ===
                                 // Logic: Delivery Date <= Order Creation Date + Max Supply Time
                                 TotalDeliveredOnTime = deliveredItems.Count(d =>
                                 {
                                     // We must fetch the Order to get the 'OrderDate'
                                     DO.Order? o = s_dal.Order.Read(d.OrderID);

                                     // Defensive Check: If Order is missing (Data Integrity Issue)
                                     if (o == null)
                                     {
                                         // --- STRICT MODE (For Reference) ---
                                         // If you want to enforce strict data integrity, un
                                         // below:
                                         throw new BlDataConsistencyException($"Data Integrity Error: Order {d.OrderID} referenced in Delivery {d.Id} does not exist.");
                                     }

                                     DateTime maxTime = o.OrderDate + maxSupplyTime;
                                     return d.EndTime <= maxTime; // Check if on time
                                 }),

                                 // === Calculation: Total Delivered Late ===
                                 // Logic: Delivery Date > Order Creation Date + Max Supply Time
                                 TotalDeliveredLate = deliveredItems.Count(d =>
                                 {
                                     DO.Order? o = s_dal.Order.Read(d.OrderID);

                                     // Defensive Check
                                     if (o == null)
                                     {
                                         // --- STRICT MODE (For Reference) ---
                                         throw new BlDataConsistencyException($"Data Integrity Error: Order {d.OrderID} referenced in Delivery {d.Id} does not exist.");
                                     }

                                     DateTime maxTime = o.OrderDate + maxSupplyTime;
                                     return d.EndTime > maxTime; // Check if late
                                 }),

                                 // Check if there is an active order (Delivery with no EndTime)
                                 OrderInProgressId = courierDeliveries.FirstOrDefault(d => d.EndTime == null)?.OrderID
                             };

            // 5. Sorting
            if (sortBy != null)
            {
                switch (sortBy)
                {
                    case BO.CourierSortBy.Name:
                        boCouriers = boCouriers.OrderBy(c => c.Name);
                        break;

                    case BO.CourierSortBy.IsActive:
                        // Sort descending to show Active (true) before Inactive (false)
                        boCouriers = boCouriers.OrderByDescending(c => c.IsActive);
                        break;

                    case BO.CourierSortBy.DeliveryType:
                        boCouriers = boCouriers.OrderBy(c => c.DeliveryType);
                        break;

                    case BO.CourierSortBy.StartWorkDate:
                        boCouriers = boCouriers.OrderBy(c => c.StartWorkDate);
                        break;

                    case BO.CourierSortBy.TotalDeliveredOnTime:
                        // Descending: Show best performers first
                        boCouriers = boCouriers.OrderByDescending(c => c.TotalDeliveredOnTime);
                        break;

                    case BO.CourierSortBy.TotalDeliveredLate:
                        // Descending: Show worst performers first (management view)
                        boCouriers = boCouriers.OrderByDescending(c => c.TotalDeliveredLate);
                        break;

                    case BO.CourierSortBy.Id:
                    default:
                        boCouriers = boCouriers.OrderBy(c => c.Id);
                        break;
                }
            }
            else
            {
                // Default sort by ID if no sort criteria provided
                boCouriers = boCouriers.OrderBy(c => c.Id);
            }

            return boCouriers;
        }

        /// <summary>
        /// Updates existing courier details.
        /// Handles validation, permissions, and logic for read-only fields.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the update</param>
        /// <param name="boCourier">The updated courier object containing new values</param>
        internal static void UpdateCourier(int requesterId, BO.Courier boCourier)
        {
            // 1. Permission Check
            // Allowed if requester is Admin OR the Courier updating their own profile
            if (requesterId != s_dal.Config.AdminID && requesterId != boCourier.Id)
            {
                throw new BlSecurityException("Access Denied: You can only update your own profile.");
            }

            // 2. Retrieve Existing Data (DO)
            // We fetch the 'Old' record to preserve immutable data (like StartDate) and check for changes
            DO.Courier? doCourierOld = s_dal.Courier.Read(boCourier.Id);
            if (doCourierOld == null)
            {
                throw new BlDoesNotExistException($"Courier with ID {boCourier.Id} does not exist.");
            }

            // 3. Validation (Check formats)
            TestValidName(boCourier.Name);
            TestValidPhone(boCourier.Phone);
            TestValidEmail(boCourier.Email);
            TestValidMaxDistance(boCourier.MaxDistance);

            // Default to existing distance if null
            double newMaxDistance = (double)(boCourier.MaxDistance ?? doCourierOld.MaxDeliveryDistance ?? s_dal.Config.MaxRange);


            // 4. Password Logic
            // Start with the existing password (do not change it by default)
            string finalPassword = doCourierOld.Password;

            // Only proceed if the user entered a value in the password field
            if (!string.IsNullOrEmpty(boCourier.Password))
            {
                if (boCourier.Password == doCourierOld.Password) { }
                // Calculate the hash of the new input to compare with the stored hash
                //string newPassHash = Tools.hashPassword(boCourier.Password);
                // Only update if the password is logically DIFFERENT from the old one
                //if (newPassHash != doCourierOld.Password)
                else
                {
                    // Validate strength on the PLAIN TEXT (Original input)
                    Tools.TestStrongPassword(boCourier.Password);

                    // Set the final password to the encrypted version
                    finalPassword = Tools.hashPassword(boCourier.Password); ;
                }
            }


            // 5. Logic for 'IsActive' (Business Rule)
            // Only Admin can change the active status. 
            // If a courier tries to change it, we ignore their input and keep the old status.
            bool finalIsActive = doCourierOld.IsActive; // Default to old
            if (requesterId == s_dal.Config.AdminID)
            {
                finalIsActive = boCourier.IsActive; // Allow change for Admin
            }

            // A. Check if the vehicle type has changed (Compare new BO type with old DO type)
            if (boCourier.DeliveryType != (BO.DeliveryType)doCourierOld.DeliveryType)
            {
                // B. If changed, check DAL for any active delivery (EndTime is null) for this courier
                bool isBusy = s_dal.Delivery.ReadAll(d => d.CourierID == boCourier.Id && d.EndTime == null).Any();

                if (isBusy)
                {
                    // If busy, throw exception as changing vehicle type would invalidate travel calculations
                    throw new BlInvalidOperationException("Action Blocked: Cannot change vehicle type while the courier is currently handling an active delivery.");
                }
            }

            // 6. Mapping (BO -> DO) using 'with'
            // We purposely ignore 'StartWorkDate' from the input BO to ensure it remains immutable.
            // 'TotalDelivered...' and 'CurrentOrder' are BO-only fields, so they don't exist in DO and won't be updated.
            DO.Courier doCourierNew = doCourierOld with
            {
                FullName = boCourier.Name,
                Phone = boCourier.Phone,
                Email = boCourier.Email,
                Password = finalPassword,       // The decided password
                IsActive = finalIsActive,       // The decided status (Admin logic)
                DeliveryType = (DO.DeliveryType)boCourier.DeliveryType,
                MaxDeliveryDistance = newMaxDistance
                // Note: StartWorkDate is NOT listed here, so 'with' keeps the original value from doCourierOld.
            };

            // 7. Update in DAL
            try
            {
                s_dal.Courier.Update(doCourierNew);
            }
            catch (DO.DalDoesNotExistException ex)
            {
                throw new BlDoesNotExistException($"Failed to update: Courier {boCourier.Id} not found.", ex);
            }

            Observers.NotifyItemUpdated(boCourier.Id); //stage 5 - Update specific item view
            Observers.NotifyListUpdated(); //stage 5 - Update List view
        }

        /// <summary>
        /// Periodic check to update courier status based on inactivity.
        /// If a courier hasn't made a delivery within the InactivityRange, they are marked as inactive.
        /// </summary>
        internal static void UpdateInactiveCouriers(DateTime oldClock, DateTime newClock)
        {
            // Get the inactivity threshold from config (e.g., 30 days)
            TimeSpan? inactivityRange = s_dal.Config.InactivityRange;

            // Calculate the cutoff date
            DateTime cutoffDate = newClock - inactivityRange.Value;

            // Get all ACTIVE couriers
            var activeCouriers = s_dal.Courier.ReadAll(c => c.IsActive);
            bool anyUpdated = false; //stage 5

            foreach (var courier in activeCouriers)
            {

                bool hasActiveDelivery = s_dal.Delivery.ReadAll(d => d.CourierID == courier.Id && d.EndTime == null).Any();

                if (hasActiveDelivery)
                {
                    // If they are currently delivering, they are definitely active! 
                    // Skip the inactivity check for this courier.
                    continue;
                }

                // Check their last delivery time
                // We look for the latest 'EndTime' of any delivery by this courier
                var lastDelivery = s_dal.Delivery.ReadAll(d => d.CourierID == courier.Id && d.EndTime != null)
                                                 .OrderByDescending(d => d.EndTime)
                                                 .FirstOrDefault();

                DateTime lastActiveTime = lastDelivery?.EndTime ?? courier.StartWorkDate; // Use start date if no deliveries

                // If the last activity was before the cutoff date, mark as inactive
                if (lastActiveTime < cutoffDate)
                {
                    anyUpdated = true; //stage 5
                    DO.Courier updatedCourier = courier with { IsActive = false };
                    s_dal.Courier.Update(updatedCourier);
                    Observers.NotifyItemUpdated(courier.Id); //stage 5 - Notify about specific courier change
                }
            }
            if (anyUpdated) //stage 5
                Observers.NotifyListUpdated(); //stage 5 - Notify list changed
        }
    }
}

