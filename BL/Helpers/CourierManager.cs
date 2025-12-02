
using BlImplementation;
using BO;
using DalApi;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;


namespace Helpers
{
    internal static class CourierManager
    {
        private static IDal s_dal = Factory.Get; //stage 4
        // ----- PRIVATE HELPER METHODS -----

        // Generates an initial password for a new courier
        private static string GenerateInitialPassword()
        {
            const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string lower = "abcdefghijklmnopqrstuvwxyz";
            const string digits = "0123456789";
            const string special = "!@#$%^&*()-_=+[]{}";

            string allChars = upper + lower + digits + special;
            Random random = new Random();

            // Ensure at least one of each category
            List<char> password = new List<char>
            {
                upper[random.Next(upper.Length)],
                lower[random.Next(lower.Length)],
                digits[random.Next(digits.Length)],
                special[random.Next(special.Length)]
            };

            // Fill remaining positions until length >= 8 (or any rule you want)
            while (password.Count < 8)
            {
                password.Add(allChars[random.Next(allChars.Length)]);
            }

            // Shuffle password for randomness
            return new string(password.OrderBy(x => random.Next()).ToArray());
        }

        // Checks if the provided password is strong enough
        private static void TestStrongPassword(string password)
        {
            // Password must be at least 8 characters long, contain uppercase, lowercase, and a digit
            const string special = "!@#$%^&*()-_=+[]{}";
            if (string.IsNullOrEmpty(password)
                || password.Length < 8
                || !password.Any(char.IsUpper)
                || !password.Any(char.IsLower)
                || !password.Any(char.IsDigit)
                || !password.Any(c => special.Contains(c))
)
                throw new ArgumentException("Password is not strong enough.");
        }


        private static void TestValidId(int id)
        {
            if (id <= 0)
                throw new ArgumentException("Courier ID must be a positive number.");

            string idStr = id.ToString().PadLeft(9, '0');
            int sum = 0;

            for (int i = 0; i < 9; i++)
            {
                int digit = idStr[i] - '0';
                int step = digit * ((i % 2) + 1);
                sum += step > 9 ? step - 9 : step;
            }

            if (sum % 10 != 0)
                throw new ArgumentException("Invalid ID number (checksum failed).");
        }
        // Validates name format (non-empty, letters and spaces only)
        private static void TestValidName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("Full name is required.");

            string[] parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2)
                throw new ArgumentException("Full name must contain first and last name.");

            foreach (char c in fullName)
                if (!char.IsLetter(c) && c != ' ')
                    throw new ArgumentException("Full name must contain only letters and spaces.");
        }


        // Validates phone number format (10 digits, starts with '0')
        private static void TestValidPhone(string phone)
        {
            if (string.IsNullOrEmpty(phone) || phone.Length != 10 || !phone.All(char.IsDigit) || !phone.StartsWith("0"))
                throw new ArgumentException("Phone number is invalid.");
        }

        // Validates email format
        private static void TestValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email is required.");

            // Split to local part and domain part
            var parts = email.Split('@');
            if (parts.Length != 2)
                throw new ArgumentException("Invalid email structure.");

            string local = parts[0];
            string domain = parts[1];

            if (string.IsNullOrWhiteSpace(local))
                throw new ArgumentException("Email must have a user name before @.");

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
                throw new ArgumentException($"Email domain '{domain}' is not allowed.");

            // Check basic valid characters (no spaces, no illegal symbols)
            var regex = new System.Text.RegularExpressions.Regex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+$");
            if (!regex.IsMatch(email))
                throw new ArgumentException("Email contains invalid characters.");
        }
        // Validates delivery type
        private static void TestValidDeliveryType(BO.DeliveryType deliveryType)
        {
            if (!Enum.IsDefined(typeof(BO.DeliveryType), deliveryType))
                throw new ArgumentException("Invalid delivery type.");
        }

        // Validates maximum delivery distance
        private static void TestValidMaxDistance(double? maxDist)
        {
            if (maxDist <= 0)
                throw new ArgumentException("Max delivery distance must be a positive number.");

            double maxCompanyDistance = s_dal.Config.MaxRange ?? 20;

            if (maxDist > maxCompanyDistance)
                throw new ArgumentException($"Max delivery distance exceeds system limit: {maxCompanyDistance} km");
        }


        // ----- CRUD LOGIC -----

        // Adds a new courier to the system
        internal static void CreateCourier(int requesterId, Courier boCourier)
        {
            // Check if the requester is the Admin
            // Only the Admin is authorized to add new couriers
            if (requesterId != s_dal.Config.AdminID)
                throw new UnauthorizedAccessException("Only Admin can add new couriers.");

            // Assign an initial password if not provided
            if (string.IsNullOrEmpty(boCourier.Password))
                boCourier.Password = GenerateInitialPassword();

            // === VALIDATION ===

            TestValidId(boCourier.Id);
            TestStrongPassword(boCourier.Password);
            TestValidName(boCourier.Name);
            TestValidPhone(boCourier.Phone);
            TestValidEmail(boCourier.Email);
            TestValidDeliveryType(boCourier.DeliveryType);
            TestValidMaxDistance(boCourier.MaxDistance);

            if (!boCourier.MaxDistance.HasValue)
            {
                boCourier.MaxDistance = 20;
            }

            // Encrypt the password before storing
            boCourier.Password = hashPassword(boCourier.Password);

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
            catch (Exception ex)
            {
                throw new Exception($"Courier with ID={boCourier.Id} already exists", ex);
            }
        }

        //// Retrieves a courier by ID
        //internal static BO.Courier GetCourier(int id)
        //{
        //    // Fetch the courier from DAL; throw if not exists
        //    DO.Courier doCourier = s_dal.Courier.Read(id)
        //        ?? throw new Exception($"Courier with ID={id} does not exist.");

        //    // Map DO object to BO object
        //    return new BO.Courier
        //    {
        //        Id = doCourier.Id,
        //        Name = doCourier.FullName,
        //        Phone = doCourier.Phone,
        //        Email = doCourier.Email,
        //        Password = doCourier.Password,
        //        IsActive = doCourier.IsActive,
        //        MaxDistance = doCourier.MaxDeliveryDistance,
        //        DeliveryType = (BO.DeliveryType)doCourier.DeliveryType,
        //        StartWorkingDate = doCourier.StartWorkDate
        //    };
        //}

        //// Returns a list of couriers, with optional filtering and sorting
        //internal static IEnumerable<BO.CourierInList> GetAllCouriers(int requesterId, bool? isActive = null, BO.CourierSortBy? sortBy = null)
        //{
        //    var list = s_dal.Courier.ReadAll();

        //    // Filter by active status if provided
        //    if (isActive.HasValue)
        //        list = list.Where(c => c.IsActive == isActive.Value);
        //    // Map to BO list object
        //    var result = list.Select(c => new BO.CourierInList
        //    {
        //        Id = c.Id,
        //        Name = c.FullName,
        //        IsActive = c.IsActive,
        //        DeliveryType = (BO.DeliveryType)c.DeliveryType,
        //        StartWorkDate = c.StartWorkDate,
        //        TotalDeliveredOnTime = 0,
        //        TotalDeliveredLate = 0,
        //        OrderInProgressId = null
        //    });

        //    return result;
        //}

        //// Updates courier information
        //internal static void UpdateCourier(BO.Courier boCourier)
        //{
        //    // Fetch existing courier; throw if not found
        //    var doCourierOld = s_dal.Courier.Read(boCourier.Id)
        //        ?? throw new Exception($"Courier with ID={boCourier.Id} does not exist.");

        //    // Validate format
        //    TestValidPhone(boCourier.Phone);
        //    TestValidEmail(boCourier.Email);

        //    // Encrypt password if changed
        //    if (!string.IsNullOrEmpty(boCourier.Password))
        //    {
        //        TestStrongPassword(boCourier.Password);
        //        boCourier.Password = hashPassword(boCourier.Password);
        //    }

        //    // Map BO to DO using record "with" syntax
        //    var doCourierNew = doCourierOld with
        //    {
        //        FullName = boCourier.Name,
        //        Phone = boCourier.Phone,
        //        Email = boCourier.Email,
        //        Password = boCourier.Password ?? doCourierOld.Password,
        //        IsActive = boCourier.IsActive,
        //        DeliveryType = (DO.DeliveryType)boCourier.DeliveryType,
        //        StartWorkDate = AdminManager.Now,
        //        MaxDeliveryDistance = boCourier.MaxDistance

        //    };

        //    // Update in DAL
        //    s_dal.Courier.Update(doCourierNew);
        //}

        //// Deletes a courier if there are no active deliveries
        //internal static void DeleteCourier(int id)
        //{
        //    var doCourier = s_dal.Courier.Read(id)
        //        ?? throw new Exception($"Courier with ID={id} does not exist.");

        //    // Check if courier has active deliveries
        //    var hasActiveDeliveries = s_dal.Delivery.ReadAll()
        //        .Any(d => d.CourierID == id && d.DeliveryEndType == null);

        //    if (hasActiveDeliveries)
        //        throw new Exception("Cannot delete courier with active deliveries.");

        //    // Perform deletion
        //    s_dal.Courier.Delete(id);
        //}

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
                throw new System.Security.SecurityException("Access Denied: You do not have permission to view this courier's profile.");
            }

            // 1. Attempt to retrieve the Data Object (DO)
            DO.Courier? doCourier = s_dal.Courier.Read(courierId);
            if (doCourier == null)
            {
                throw new Exception($"Courier with ID {courierId} does not exist");
            }

            // 2. Statistical calculation using LINQ (Using Let/Count as required in BL)
            // Retrieve all deliveries for this courier
            var courierDeliveries = s_dal.Delivery.ReadAll(d => d.CourierID == courierId);

            // Calculate how many were delivered on time and how many were late.
            // Logic: We check deliveries that have an EndTime (completed).
            // Note: This logic depends on having a 'calculated expected time' vs 'actual time'.
            // For now, we count based on existence, logic needs to be expanded based on specific rules.
            int deliveredOnTime = courierDeliveries.Count(d => d.EndTime != null /* && d.EndTime <= d.ExpectedTime */);
            int deliveredLate = courierDeliveries.Count(d => d.EndTime != null /* && d.EndTime > d.ExpectedTime */);

            // 3. Check for an active delivery (Order in Progress) - A delivery with no EndTime
            DO.Delivery? activeDeliveryDo = courierDeliveries.FirstOrDefault(d => d.EndTime == null);
            BO.OrderInProgress? orderInProgress = null;

            if (activeDeliveryDo != null)
            {
                // If there is an active delivery, build its logical object
                try
                {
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
                        double? actualDist = DeliveryManager.GetActualDistance(
                            s_dal.Config.FullAddress,
                            orderDo.FullAddress,
                            (BO.DeliveryType)doCourier.DeliveryType
                             );
                        BO.ScheduleStatus ScheduleStatus = OrderManager.GetScheduleStatus(orderDo.Id);




                        orderInProgress = new BO.OrderInProgress()
                        {
                            DeliveryId = 
                            OrderId = orderDo.Id,
                            OrderType = orderDo.OrderType,
                            Description= orderDo.Description,
                            AirDistance = airDistance,
                            ActualDistance = actualDist,
                            CustomerName = orderDo.CustomerName,
                            CustomerPhone = orderDo.CustomerPhone,
                            OrderCreated = orderDo.OrderDate,
                            DeliveryStarted = 
                            ExpectedDeliveryTime =
                            MaxDeliveryTime =
                            OrderStatus = derivedStatus,
                            ScheduleStatus = ScheduleStatus,
                            TimeRemaining = 

                        };
                    }
                }
                catch (DO.DalDoesNotExistException)
                {
                    // Ignore inconsistencies if data is momentarily out of sync
                }
            }

            // 4. Create and return the BO object
            return new BO.Courier()
            {
                Id = doCourier.Id,
                Name = doCourier.FullName,
                Email = doCourier.Email,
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
                throw new System.Security.SecurityException("Access Denied: Only an admin can delete a courier.");
            }

            // 2. Logical Check: Can the courier be deleted?
            // Condition: "Provided he is not currently handling or has never handled any order"
            // This implies that the courier's ID must not appear in the Delivery table at all.
            bool hasDeliveries = s_dal.Delivery.ReadAll(d => d.CourierID == courierId).Any();

            if (hasDeliveries)
            {
                throw new Exception("Cannot delete a courier who is handling or has handled orders.");
            }

            // 3. Perform Deletion in DAL
            try
            {
                s_dal.Courier.Delete(courierId);
            }
            catch (DO.DalDoesNotExistException ex)
            {
                throw new Exception($"Courier with ID {courierId} does not exist.", ex);
            }
        }

        internal static UserRole LoginHelper(int requesterId, string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new Exception("Password cannot be empty");

            // Stage A: Check if the user is a manager
            // According to the documents, the manager's ID is stored in the configuration
            int adminId = s_dal.Config.AdminID; // Assumption: This is how the field is named in DalApi.IConfig

            if (requesterId == adminId)
            {
                // User identified as manager - now checking the password
                // Assumption: The manager's password is also stored in Config (according to the bonuses document)
                string? storedAdminPass = s_dal.Config.AdminPassword;

                // If there is no password for the manager yet (initial setup), allow entry or check against default
                if (storedAdminPass == hashPassword(password))
                {
                    return BO.UserRole.Admin;
                }
                else
                {
                    throw new Exception("Incorrect password for Manager");
                }
            }

            // Stage B: Check if the user is a courier
            DO.Courier? doCourier = s_dal.Courier.Read(requesterId);

            if (doCourier != null)
            {


                // 2. Check password
                string inputHash = hashPassword(password);
                if (doCourier.Password == inputHash)
                {
                    return BO.UserRole.Courier;
                }
                else
                {
                    throw new Exception("Incorrect password for Courier");
                }
            }

            // Stage C: If we reached here - the user was not found as a manager nor as a courier
            throw new Exception($"User with ID {requesterId} does not exist in the system");


        }
        /// <summary>
        /// Private helper function for password hashing (SHA256).
        /// Bonus: Encrypted storage in the database.
        /// </summary>
        private static string hashPassword(string password)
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

    }


}

