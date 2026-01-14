
using BO;
using DalApi;
using DO;
using System.Globalization;
using System.Linq;
using System.Net;

namespace Helpers
{
    internal static class OrderManager
    {
        private static IDal s_dal = Factory.Get; //stage 4
        internal static ObserverManager Observers = new(); //stage 5 


        /// <summary>
        /// Helper method to calculate the Order Status (Approved, Associated, OnTheWay, Delivered).
        /// Based on the existence and timestamps of the related Delivery entity.
        /// </summary>
        /// <param name="orderId">The ID of the order</param>
        /// <returns>BO.OrderStatus</returns>
        internal static BO.OrderStatus GetOrderStatus(int orderId)
        {
            // 1. Verify Order exists
            DO.Order? orderDo = s_dal.Order.Read(orderId);

            if (orderDo == null)
                throw new BlDoesNotExistException($"Order with ID {orderId} does not exist");

            // 2. Try to find the related delivery (Active or Last known)
            // Note: Assuming we take the last or active delivery
            DO.Delivery? delivery = s_dal.Delivery.ReadAll(d => d.OrderID == orderId)
                                                  .OrderByDescending(d => d.Id) // Taking the last created one
                                                  .FirstOrDefault();

            // 3. Determine status

            // Case A: No delivery created yet -> Open (Approved)
            if (delivery == null)
                return BO.OrderStatus.Open;

            // Case B: Delivery has ended (has EndTime) - here we need to check how it ended
            if (delivery.EndTime != null)
            {
                // Assume DO.Delivery has a field named EndStatus or Result of type Enum
                // Representing "Delivery Completion Type" (Delivered, Refused, Canceled)

                switch (delivery.DeliveryEndType)
                {
                    case DO.DeliveryEndType.Delivered:
                        return BO.OrderStatus.Delivered; // Delivered

                    case DO.DeliveryEndType.Refused:
                        return BO.OrderStatus.Refused; // Customer refused

                    case DO.DeliveryEndType.Cancelled:
                        return BO.OrderStatus.Cancelled; // Canceled

                    case DO.DeliveryEndType.NotAtHome:
                        return BO.OrderStatus.Open; // Open

                    case DO.DeliveryEndType.Failed:
                        return BO.OrderStatus.Open; // Open

                    default: // Default or other types (like "customer not home" which returns to open status?)
                        return BO.OrderStatus.Delivered;
                }
            }

            // Case C: Delivery started but not yet ended -> InProgress
            if (delivery.StartTime != DateTime.MinValue && delivery.EndTime == null)
                return BO.OrderStatus.InProgress;

            // Case D: Delivery created but not yet collected -> Associated (also considered part of "In Progress" or preliminary stage)
            return BO.OrderStatus.InProgress;
        }


        /// <summary>
        /// Calculates the air distance (straight line) between two geographic coordinates using the Haversine formula.
        /// </summary>
        /// <param name="lat1">Latitude of point 1</param>
        /// <param name="lon1">Longitude of point 1</param>
        /// <param name="lat2">Latitude of point 2</param>
        /// <param name="lon2">Longitude of point 2</param>
        /// <returns>Distance in kilometers</returns>
        internal static double CalculateAirDistance(double lat1, double lon1, double? lat2, double? lon2)
        {
            if (lat2 == null || lon2 == null)
                throw new BlCalculationException("Latitude and Longitude of company cannot be null");

            double r = 6371; // Radius of the earth in km
            double dLat = ToRadians(lat2.Value - lat1);
            double dLon = ToRadians(lon2.Value - lon1);

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2.Value)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return r * c; // Distance in km
        }

        private static double ToRadians(double angle)
        {
            return Math.PI * angle / 180.0;
        }

        /// <summary>
        /// Helper method to calculate Schedule Status (OnTime, InRisk, Late).
        /// Logic is based on Config times (MaxDeliveryTime, RiskRange) and System Clock vs. Delivery Time.
        /// </summary>
        /// <param name="orderId">The ID of the order</param>
        /// <returns>BO.ScheduleStatus</returns>
        internal static BO.ScheduleStatus GetScheduleStatus(int orderId)
        {
            // 1. Retrieve Order Data
            DO.Order? orderDo = s_dal.Order.Read(orderId);
            if (orderDo == null)
                throw new BlDoesNotExistException($"Order with ID {orderId} does not exist");

            // Retrieve the relevant delivery (if exists)
            DO.Delivery? delivery = s_dal.Delivery.ReadAll(d => d.OrderID == orderId)
                                                  .OrderByDescending(d => d.Id)
                                                  .FirstOrDefault();

            // 2. Get Configuration Times (Prerequisite: These must exist in DAL IConfig)
            // "MaxDeliveryTime" - The maximum time allowed for delivery
            // "RiskRange" - The time range before the deadline where the order is considered "In Risk"
            TimeSpan maxTime = s_dal.Config.MaxDeliveryTime;
            TimeSpan riskRange = s_dal.Config.RiskRange;

            // 3. Calculate Deadlines
            // Start time is the time the order was opened [cite: 200]
            DateTime startTime = orderDo.OrderDate;

            // The absolute deadline
            DateTime maxDeadline = startTime + maxTime;

            // The time when the order enters "Risk" state
            DateTime startRiskTime = maxDeadline - riskRange;

            // 4. Determine Status based on whether the order is Open or Closed

            // CASE A: The order is CLOSED (Delivery finished)
            if (delivery != null && delivery.EndTime != null)
            {
                // "The order is closed and end time is after max delivery time" -> Late [cite: 219]
                if (delivery.EndTime > maxDeadline)
                    return BO.ScheduleStatus.Late;

                // "The order is closed and end time is up to max delivery time" -> OnTime [cite: 214]
                return BO.ScheduleStatus.OnTime;
            }

            // CASE B: The order is OPEN / IN PROGRESS (Not yet finished)
            // We compare against the current System Clock
            DateTime now = AdminManager.Now;

            // "Order is open... and its max delivery time has passed" -> Late [cite: 218]
            if (now > maxDeadline)
                return BO.ScheduleStatus.Late;

            // "Order is open... and has less than risk range left" -> InRisk [cite: 215]
            if (now > startRiskTime)
                return BO.ScheduleStatus.InRisk;

            // "Order is open... and enough time remains" -> OnTime [cite: 213]
            return BO.ScheduleStatus.OnTime;
        }


        /// <summary>
        /// Calculates the maximum delivery time (deadline) for an order.
        /// Logic: Order Creation Date + Company's Max Supply Time (from configuration).
        /// </summary>
        /// <param name="orderDate">The date and time the order
        internal static DateTime GetMaxDeliveryTime(DateTime orderDate)
        {
            TimeSpan maxSupplyTime = s_dal.Config.MaxDeliveryTime;

            return orderDate + maxSupplyTime;
        }

        /// <summary>
        /// Calculates the remaining time until the delivery deadline.
        /// Logic: Max Delivery Time - Current System Clock (AdminManager.Now).
        /// </summary>
        /// <param name="maxDeliveryTime">The absolute deadline for the order</param>
        /// <returns>TimeSpan representing time left (negative value indicates the order is overdue)</returns>
        internal static TimeSpan GetTimeRemaining(DateTime maxDeliveryTime)
        {
            return maxDeliveryTime - AdminManager.Now;
        }

        /// <summary>
        /// Calculates the total processing time of an order.
        /// Logic: If the order is still open/in progress (no end time for the last delivery), returns 00:00:00.
        /// Otherwise, calculates the difference between the delivery end time and the order creation time.
        /// </summary>
        /// <param name="orderCreationDate">The date and time the order was created</param>
        /// <param name="lastDeliveryEndTime">The time the last delivery ended (if exists)</param>
        /// <returns>TimeSpan representing the processing duration</returns>
        internal static TimeSpan CalculateTotalProcessingTime(DateTime orderCreationDate, DateTime? lastDeliveryEndTime)
        {
            // If there is no end time (null), it means the processing is not yet finished
            if (lastDeliveryEndTime == null)
            {
                return TimeSpan.Zero;
            }

            // Calculate the difference: End time minus Start time
            return lastDeliveryEndTime.Value - orderCreationDate;
        }

        /// <summary>
        /// Returns a 2D array summary of orders count by Status and Schedule Status.
        /// Only Admin is allowed to perform this action.
        /// </summary>
        /// <param name="requesterId">The ID of the user making the request</param>
        /// <returns>A 2D integer array [OrderStatus, ScheduleStatus]</returns>
        internal static int[,] GetOrdersSummary(int requesterId)
        {
            // 1. Permission Check: Only Admin can view orders summary.
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlSecurityException("Access Denied: Only Admin can view orders summary.");
            }

            // 2. Retrieve all orders from DAL
            IEnumerable<DO.Order> allOrders = s_dal.Order.ReadAll();

            // 3. GroupBy Logic (Mandatory per requirements)
            // We calculate the statuses for each order and then group them by the pair of statuses.
            var groups = from order in allOrders
                             // Calculate statuses for each order (using internal helper methods)
                         let oStatus = GetOrderStatus(order.Id)
                         let sStatus = GetScheduleStatus(order.Id)

                         // Group by a composite key (Status pair)
                         group order by new { OrderStatus = oStatus, ScheduleStatus = sStatus } into g

                         select new
                         {
                             Status = g.Key.OrderStatus,
                             Schedule = g.Key.ScheduleStatus,
                             Count = g.Count()
                         };

            // 4. Create the 2D Array
            // The array size is determined dynamically based on the number of Enum values
            // (This ensures it works even if new statuses are added in the future).
            int maxOrderStatus = Enum.GetValues(typeof(BO.OrderStatus)).Length;
            int maxScheduleStatus = Enum.GetValues(typeof(BO.ScheduleStatus)).Length;

            int[,] summaryMatrix = new int[maxOrderStatus, maxScheduleStatus];

            // 5. Populate the Array
            // The array is initialized with zeros by default; we only update cells where groups exist.
            foreach (var item in groups)
            {
                // Cast Enum to integer (index) to map into the matrix coordinates
                int rowIndex = (int)item.Status;
                int colIndex = (int)item.Schedule;

                summaryMatrix[rowIndex, colIndex] = item.Count;
            }

            return summaryMatrix;
        }

        /// <summary>
        /// Retrieves a list of orders for the management screen with optional filtering and sorting.
        /// Includes logic for calculating statuses, remaining time, and processing time.
        /// Only accessible by the Admin.
        /// </summary>
        /// <param name="requesterId">The ID of the user making the request</param>
        /// <param name="filterField">The field to filter by (optional)</param>
        /// <param name="filterValue">The value to match for the filter (optional)</param>
        /// <param name="sortField">The field to sort by (optional)</param>
        /// <returns>Collection of OrderInList objects</returns>
        internal static IEnumerable<OrderInList> GetOrdersList(int requesterId, OrderInListSortBy? filterField, object? filterValue, OrderInListSortBy? sortField)
        {
            // 1. Permission Check: Only Admin can view the full orders list
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlSecurityException("Access Denied: Only Admin can view the orders list.");
            }

            // 2. Retrieve Data: Fetch all orders from DAL
            IEnumerable<DO.Order> doOrders = s_dal.Order.ReadAll();

            // 3. Projection (DO -> BO)
            // Create the logical list and calculate properties for each order
            var query = from doOrder in doOrders
                            // A. Get all deliveries related to this order
                        let deliveries = s_dal.Delivery.ReadAll(d => d.OrderID == doOrder.Id)

                        // B. Find the last delivery (if exists), assuming higher ID means later creation
                        let lastDelivery = deliveries.OrderByDescending(d => d.Id).FirstOrDefault()

                        // C. Calculate Logic Statuses using internal helpers
                        let oStatus = GetOrderStatus(doOrder.Id)
                        let sStatus = GetScheduleStatus(doOrder.Id)

                        // D. Calculate Max Delivery Time (Deadline)
                        let maxDeliveryTime = GetMaxDeliveryTime(doOrder.OrderDate)

                        // Check if the order is closed (Delivered/Refused/Cancelled) to determine if we should count remaining time
                        let isClosed = (oStatus == BO.OrderStatus.Delivered || oStatus == BO.OrderStatus.Refused || oStatus == BO.OrderStatus.Cancelled)

                        // Calculate Air Distance
                        let dist = CalculateAirDistance(doOrder.Latitude, doOrder.Longitude, s_dal.Config.Latitude, s_dal.Config.Longitude)

                        select new BO.OrderInList
                        {
                            OrderId = doOrder.Id, // Maps to OrderId
                            DeliveryId = lastDelivery?.Id, // Nullable if no delivery exists
                            OrderType = (BO.OrderType)doOrder.OrderType,

                            AirDistance = dist,
                            Status = oStatus,
                            ScheduleStatus = sStatus,

                            // --- Calculation: Total Deliveries ---
                            // We count the number of delivery attempts found in the 'deliveries' collection
                            TotalDeliveries = deliveries.Count(),

                            // --- Calculation: Time Remaining ---
                            // If closed -> 0. Otherwise -> Deadline minus Current Time.
                            TimeLeft = isClosed ? TimeSpan.Zero : GetTimeRemaining(maxDeliveryTime),

                            // --- Calculation: Total Processing Time ---
                            // If still open -> 0. Otherwise -> End Time minus Start Time.
                            TotalProcessingTime = CalculateTotalProcessingTime(doOrder.OrderDate, lastDelivery?.EndTime)
                        };

            // Materialize to list in memory to allow dynamic filtering/sorting
            IEnumerable<BO.OrderInList> boOrders = query.ToList();

            // 4. Filtering Logic
            // Only apply filter if both the field type and the value are provided
            if (filterField != null && filterValue != null)
            {
                switch (filterField)
                {
                    // Enum: Status -> BO Property: OrderStatus
                    case BO.OrderInListSortBy.Status:
                        if (filterValue is BO.OrderStatus oStatusVal)
                            boOrders = boOrders.Where(o => o.Status == oStatusVal);
                        else throw new BlValidationException("Filter type mismatch: Expected OrderStatus");
                        break;

                    case BO.OrderInListSortBy.ScheduleStatus:
                        if (filterValue is BO.ScheduleStatus sStatusVal)
                            boOrders = boOrders.Where(o => o.ScheduleStatus == sStatusVal);
                        else throw new BlValidationException("Filter type mismatch: Expected ScheduleStatus");
                        break;

                    case BO.OrderInListSortBy.OrderType:
                        if (filterValue is BO.OrderType typeVal)
                            boOrders = boOrders.Where(o => o.OrderType == typeVal);
                        else throw new BlValidationException("Filter type mismatch: Expected OrderType");
                        break;

                    // Numeric Filters
                    case BO.OrderInListSortBy.OrderId:
                        if (filterValue is int idVal) boOrders = boOrders.Where(o => o.OrderId == idVal);
                        else throw new BlValidationException("Filter type mismatch: Expected int for OrderId");
                        break;

                    case BO.OrderInListSortBy.DeliveryId:
                        if (filterValue is int delId) boOrders = boOrders.Where(o => o.DeliveryId == delId);
                        else throw new BlValidationException("Filter type mismatch: Expected int for DeliveryId");
                        break;

                    // Enum: TotalDeliveries -> BO Property: AmountOfDeliveries
                    case BO.OrderInListSortBy.TotalDeliveries:
                        if (filterValue is int amount) boOrders = boOrders.Where(o => o.TotalDeliveries == amount);
                        else throw new BlValidationException("Filter type mismatch: Expected int for TotalDeliveries");
                        break;

                    case BO.OrderInListSortBy.AirDistance:
                        if (filterValue is double distVal) boOrders = boOrders.Where(o => Math.Abs(o.AirDistance - distVal) < 0.1);
                        else throw new BlValidationException("Filter type mismatch: Expected double for AirDistance");
                        break;

                    case BO.OrderInListSortBy.TimeLeft:
                        if (filterValue is TimeSpan timeVal) boOrders = boOrders.Where(o => o.TimeLeft == timeVal);
                        else throw new BlValidationException("Filter type mismatch: Expected TimeSpan");
                        break;

                    case BO.OrderInListSortBy.TotalProcessingTime:
                        if (filterValue is TimeSpan procTimeVal) boOrders = boOrders.Where(o => o.TotalProcessingTime == procTimeVal);
                        else throw new BlValidationException("Filter type mismatch: Expected TimeSpan");
                        break;
                }
            }

            // 5. Sorting Logic
            // Default sort: By OrderStatus (if sortField is null)
            switch (sortField)
            {
                case BO.OrderInListSortBy.OrderId:
                    boOrders = boOrders.OrderBy(o => o.OrderId);
                    break;
                case BO.OrderInListSortBy.DeliveryId:
                    boOrders = boOrders.OrderBy(o => o.DeliveryId);
                    break;
                case BO.OrderInListSortBy.OrderType:
                    boOrders = boOrders.OrderBy(o => o.OrderType);
                    break;
                case BO.OrderInListSortBy.AirDistance:
                    boOrders = boOrders.OrderBy(o => o.AirDistance);
                    break;
                case BO.OrderInListSortBy.Status:
                    boOrders = boOrders.OrderBy(o => o.Status);
                    break;
                case BO.OrderInListSortBy.ScheduleStatus:
                    boOrders = boOrders.OrderBy(o => o.ScheduleStatus);
                    break;

                // Enum: TimeLeft -> BO Property: TimeRemaining
                case BO.OrderInListSortBy.TimeLeft:
                    boOrders = boOrders.OrderBy(o => o.TimeLeft);
                    break;

                // Enum: TotalProcessingTime -> BO Property: TimeProcessing
                case BO.OrderInListSortBy.TotalProcessingTime:
                    boOrders = boOrders.OrderBy(o => o.TotalProcessingTime);
                    break;

                // Enum: TotalDeliveries -> BO Property: AmountOfDeliveries
                case BO.OrderInListSortBy.TotalDeliveries:
                    boOrders = boOrders.OrderByDescending(o => o.TotalDeliveries);
                    break;

                default:
                    boOrders = boOrders.OrderBy(o => o.Status);
                    break;
            }
            return boOrders;
        }

        /// <summary>
        /// Retrieves the full details of a specific order (for "Single Order Management" screen).
        /// Calculates statuses, retrieves assigned courier info, and returns the full BO object.
        /// Accessible only by the Admin.
        /// </summary>
        /// <param name="requesterId">The ID of the user making the request</param>
        /// <param name="orderId">The ID of the order to retrieve</param>
        /// <returns>Full BO.Order object</returns>
        internal static BO.Order GetOrder(int requesterId, int orderId)
        {
            // 1. Permission Check
            // Only the Admin is allowed to view full order details.
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlSecurityException("Access Denied: Only Admin can view order details.");
            }

            // 2. Retrieve Order Data from DAL (DO)
            DO.Order? doOrder = s_dal.Order.Read(orderId);

            // Strict Check: If the order does not exist, throw a specific exception.
            if (doOrder == null)
            {
                throw new BlDoesNotExistException($"Order with ID {orderId} does not exist.");
            }

            // 3. Retrieve Related Data (Deliveries)
            // Fetch all deliveries associated with this order ID.
            var doDeliveries = s_dal.Delivery.ReadAll(d => d.OrderID == orderId);

            DO.Delivery? lastDelivery = doDeliveries.OrderByDescending(d => d.Id).FirstOrDefault();

            // 4. Calculate Logic Values (Status, Distance, Times)
            // Calculate logical statuses using internal helper methods
            BO.OrderStatus oStatus = GetOrderStatus(orderId);
            BO.ScheduleStatus sStatus = GetScheduleStatus(orderId);

            // Calculate Air Distance between Company and Customer
            double dist = CalculateAirDistance(doOrder.Latitude, doOrder.Longitude, s_dal.Config.Latitude, s_dal.Config.Longitude);

            // Calculate Max Delivery Time (Deadline)
            DateTime maxDeliveryTime = GetMaxDeliveryTime(doOrder.OrderDate);

            // Determine if the order is closed (Delivered, Refused, or Cancelled) to stop the timer.
            bool isClosed = (oStatus == BO.OrderStatus.Delivered || oStatus == BO.OrderStatus.Refused || oStatus == BO.OrderStatus.Cancelled);

            // Calculate Remaining Time: If closed -> 0, otherwise -> Deadline minus Current Time.
            TimeSpan remainingTime = isClosed ? TimeSpan.Zero : GetTimeRemaining(maxDeliveryTime);

            // --- Calculation: Expected Delivery Time ---
            // We can only calculate this if there is an active delivery in progress (not finished yet)
            DateTime? expectedTime = null;
            if (lastDelivery != null && lastDelivery.EndTime == null)
            {
                // Try to calculate expected time based on actual distance and vehicle speed
                // Note: ActualDistance might be null if not yet calculated by simulator/geocoding
                if (lastDelivery.ActualDistance != null)
                {
                    expectedTime = DeliveryManager.GetExpectedDeliveryTime(
                        lastDelivery.StartTime,
                        lastDelivery.ActualDistance,
                        lastDelivery.DeliveryType
                    );
                }
            }

            // 5. Build the List of Deliveries (With Strict Data Integrity)
            // Map each DO.Delivery to BO.DeliveryPerOrderInList
            List<BO.DeliveryPerOrderInList> deliveriesList = doDeliveries.Select(d =>
            {
                // Initialize defaults based on requirements:
                // CourierId can be null.
                int? courierId = null;
                // CourierName cannot be null (must be string), defaulting to empty if not assigned.
                string courierName = "";

                // Check if a courier is assigned to this delivery (ID is not 0)
                if (d.CourierID != 0)
                {
                    courierId = d.CourierID;

                    // Attempt to read the courier from DAL
                    DO.Courier? c = s_dal.Courier.Read(d.CourierID);

                    // === STRICT DATA INTEGRITY CHECK ===
                    // If the delivery record points to a courier ID that does not exist in the DB,
                    // this is a critical data error. We must throw an exception.
                    if (c == null)
                    {
                        throw new BlDataConsistencyException($"Data Integrity Error: Delivery {d.Id} points to non-existent Courier {d.CourierID}");
                    }

                    // Courier exists, so we populate the name
                    courierName = c.FullName;
                }

                return new BO.DeliveryPerOrderInList
                {
                    // Map fields according to BO definition:
                    DeliveryId = d.Id,

                    CourierId = courierId,      // Nullable int
                    CourierName = courierName,  // String (never null)

                    DeliveryType = (BO.DeliveryType)d.DeliveryType,
                    StartTime = d.StartTime,

                    // Map EndType (Nullable Enum)
                    EndType = (BO.DeliveryEndType?)d.DeliveryEndType,

                    EndTime = d.EndTime
                };
            }).ToList();

            // 6. Create and Return the final BO.Order object
            return new BO.Order
            {
                // Identifiers & Type
                Id = doOrder.Id,
                Type = (BO.OrderType)doOrder.OrderType,
                Description = doOrder.Description,

                // Address & Location (Mapped from DO)
                Address = doOrder.FullAddress,
                Latitude = doOrder.Latitude,
                Longitude = doOrder.Longitude,

                // Calculated Distance
                AirDistance = dist,

                // Customer Details
                CustomerName = doOrder.CustomerName,
                CustomerPhone = doOrder.CustomerPhone,

                // Attributes Mapping:
                Attributes = doOrder.WeightVolume,

                // Dates & Times
                OpenTime = doOrder.OrderDate,         // Mapped to OpenTime property
                MaxDeliveryTime = maxDeliveryTime,    // Calculated above
                ExpectedDeliveryTime = expectedTime,          // Logic not specified, set to null
                RemainingTime = remainingTime,        // Calculated above

                // Statuses
                Status = oStatus,
                ScheduleStatus = sStatus,

                // List of Deliveries
                Deliveries = deliveriesList
            };
        }

        /// <summary>
        /// Updates an existing order.
        /// Handles validation, address verification (Geocoding), and updates related active delivery data if necessary.
        /// Only accessible by the Admin.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the update</param>
        /// <param name="boOrder">The updated order object</param>
        internal static void UpdateOrder(int requesterId, BO.Order boOrder)
        {
            // 1. Permission Check
            // Only Admin is allowed to update order details.
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlSecurityException("Access Denied: Only Admin can update orders.");
            }

            // 2. Validation (Using internal helpers from CourierManager)
            // Validate Name and Phone format
            CourierManager.TestValidName(boOrder.CustomerName);
            CourierManager.TestValidPhone(boOrder.CustomerPhone);

            // Validate that Address is not empty
            if (string.IsNullOrWhiteSpace(boOrder.Address))
            {
                throw new BlValidationException("Address cannot be empty.");
            }

            // 3. Retrieve Existing Order Data (DO)
            DO.Order? doOrderOld = s_dal.Order.Read(boOrder.Id);
            if (doOrderOld == null)
            {
                throw new BlDoesNotExistException($"Order with ID {boOrder.Id} does not exist.");
            }

            // 4. Check Order Status
            // Cannot update an order that is already closed (Delivered, Refused, or Cancelled).
            BO.OrderStatus currentStatus = GetOrderStatus(boOrder.Id);
            if (currentStatus == BO.OrderStatus.Delivered ||
                currentStatus == BO.OrderStatus.Refused ||
                currentStatus == BO.OrderStatus.Cancelled)
            {
                throw new BlInvalidOperationException("Cannot update a closed order.");
            }

            // 5. Address & Geocoding Logic
            // We need to determine if the address has changed to recalculate coordinates.
            double newLat = doOrderOld.Latitude;
            double newLon = doOrderOld.Longitude;
            string newAddress = doOrderOld.FullAddress;
            bool addressChanged = false; // Flag to indicate if we need to update the delivery later

            if (boOrder.Address != doOrderOld.FullAddress)
            {
                // Case: Address Changed
                // We MUST verify the new address exists in reality using the external service.
                var coordinates = DeliveryManager.GetCoordinates(boOrder.Address);

                // Strict Check: If coordinates are null, the address is invalid.
                if (coordinates == null)
                {
                    throw new BlValidationException($"The address '{boOrder.Address}' was not found or is invalid.");
                }


                double? distance = CalculateAirDistance(coordinates.Value.lat, coordinates.Value.lon, s_dal.Config.Latitude, s_dal.Config.Longitude);

                if (distance > s_dal.Config.MaxRange)
                    throw new BlValidationException(
                     "Order is outside the allowed delivery range");



                // Address is valid -> Update coordinates
                newLat = coordinates.Value.lat;
                newLon = coordinates.Value.lon;
                newAddress = boOrder.Address;
                addressChanged = true; // Mark as changed
            }

            // 6. Mapping (BO -> DO) using 'with'
            // Create a new DO object based on the old one, updating only modifiable fields.
            DO.Order doOrderNew = doOrderOld with
            {
                CustomerName = boOrder.CustomerName,
                CustomerPhone = boOrder.CustomerPhone,
                OrderType = (DO.OrderType)boOrder.Type,
                Description = boOrder.Description,

                // Map Weight directly (assuming BO has 'double? Weight')
                WeightVolume = boOrder.Attributes,

                // Update Location Data
                FullAddress = newAddress,
                Latitude = newLat,
                Longitude = newLon
            };

            // 7. Persist Order Update to DAL
            try
            {
                s_dal.Order.Update(doOrderNew);
            }
            catch (DO.DalDoesNotExistException ex)
            {
                throw new BlDoesNotExistException($"Failed to update Order {boOrder.Id}.", ex);
            }

            // 8. Update Active Delivery (Data Consistency)
            // If the address changed, the 'ActualDistance' in the current active delivery is now incorrect.
            // We must recalculate it.
            if (addressChanged)
            {
                // Find the active delivery for this order (EndTime is null)
                DO.Delivery? activeDelivery = s_dal.Delivery.ReadAll(d => d.OrderID == boOrder.Id && d.EndTime == null).FirstOrDefault();

                if (activeDelivery != null)
                {
                    // Recalculate Actual Distance using the new address
                    // (Assuming DeliveryManager.GetActualDistance is internal)
                    double? newDistance = DeliveryManager.GetActualDistance(
                        s_dal.Config.FullAddress, // Company Address
                        newAddress,               // New Customer Address
                        (BO.DeliveryType)activeDelivery.DeliveryType
                    );

                    // Update the delivery in DAL with the new distance
                    DO.Delivery updatedDelivery = activeDelivery with { ActualDistance = newDistance };
                    s_dal.Delivery.Update(updatedDelivery);
                }
            }
            Observers.NotifyItemUpdated(boOrder.Id); //stage 5
            Observers.NotifyListUpdated(); //stage 5
        }

        /// <summary>
        /// Cancels an order.
        /// Logic depends on the order status:
        /// 1. Open: Creates a "dummy delivery" with CourierID=0 to mark it as cancelled.
        /// 2. InProgress: Updates the current delivery status to Cancelled and sets the end time.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the cancellation (Admin)</param>
        /// <param name="orderId">The ID of the order to cancel</param>
        internal static void CancelOrder(int requesterId, int orderId)
        {
            // 1. Permission Check: Only Admin can cancel orders via this screen
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlSecurityException("Access Denied: Only Admin can cancel orders.");
            }

            // 2. Verify Order Exists
            DO.Order? orderDo = s_dal.Order.Read(orderId);
            if (orderDo == null)
                throw new BlDoesNotExistException($"Order with ID {orderId} does not exist.");

            // 3. Check Status
            // We need to know if it's Open, InProgress, or already Closed.
            BO.OrderStatus currentStatus = GetOrderStatus(orderId);

            // If already closed (Delivered, Refused, or already Cancelled), we cannot cancel again.
            if (currentStatus == BO.OrderStatus.Delivered ||
                currentStatus == BO.OrderStatus.Refused ||
                currentStatus == BO.OrderStatus.Cancelled)
            {
                throw new BlInvalidOperationException($"Cannot cancel order {orderId} because it is already closed ({currentStatus}).");
            }

            // 4. Handle Logic based on Status
            DateTime now = AdminManager.Now; // Use System Clock

            if (currentStatus == BO.OrderStatus.Open)
            {
                // CASE A: Order is Open (No delivery started yet)
                // Logic: Create a "Dummy Delivery" 
                // CourierId = 0
                // StartTime = EndTime = Now
                // EndType = Cancelled

                DO.Delivery dummyDelivery = new DO.Delivery
                {
                    OrderID = orderId,
                    CourierID = 0, // Indicates no real courier assigned
                    StartTime = now,
                    EndTime = now,
                    DeliveryEndType = DO.DeliveryEndType.Cancelled,

                    // Optional: Initialize other fields to defaults if required
                    DeliveryType = DO.DeliveryType.Walking, // Default, doesn't matter for dummy
                    ActualDistance = 0
                };

                s_dal.Delivery.Create(dummyDelivery);
            }
            else if (currentStatus == BO.OrderStatus.InProgress)
            {
                // CASE B: Order is In Progress (Assigned to a courier)
                // Logic: Update the existing active delivery 

                // Find the active delivery (the one with no EndTime)
                DO.Delivery? activeDelivery = s_dal.Delivery.ReadAll(d => d.OrderID == orderId && d.EndTime == null)
                                                            .FirstOrDefault();

                if (activeDelivery == null)
                {
                    // This is an edge case: Status says InProgress but no active delivery found.
                    // Could happen if data is corrupted. We treat it as an error or fallback to dummy.
                    throw new BlDataConsistencyException("Data Inconsistency: Order is InProgress but no active delivery found.");
                }

                // Update the delivery
                DO.Delivery updatedDelivery = activeDelivery with
                {
                    EndTime = now,
                    DeliveryEndType = DO.DeliveryEndType.Cancelled
                };

                s_dal.Delivery.Update(updatedDelivery);
            }
            Observers.NotifyItemUpdated(orderId); //stage 5
            Observers.NotifyListUpdated(); //stage 5
        }

        /// <summary>
        /// Attempts to delete an order from the system.
        /// According to project requirements, this action is strictly forbidden for all users (including Admin).
        /// This method will always throw a specific exception.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the deletion</param>
        /// <param name="orderId">The ID of the order to delete</param>
        internal static void DeleteOrder(int requesterId, int orderId)
        {
            // 1. Permission Check (Optional, but good for consistency)
            // Even though the action is forbidden, we first check who is asking.
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlSecurityException("Access Denied: Only Admin can access this function.");
            }

            // 2. Implement Restriction: Block deletion completely
            // No need to check if the order exists in DAL, because deletion is forbidden regardless.
            throw new BlInvalidOperationException("System Error: Orders cannot be deleted from the database. Use 'Cancel Order' instead.");
        }

        /// <summary>
        /// Adds a new order to the system.
        /// This method validates the input, calculates the geographic coordinates (GeoCoding) for the address,
        /// sets the creation time based on the system clock, and sends the data to the DAL.
        /// Note: The ID is generated automatically by the DAL.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the add (Must be Admin).</param>
        /// <param name="order">The logical order object containing details (Name, Phone, Address).</param>
        /// <exception cref="BlValidationException">Thrown if the requester is not the Admin.</exception>
        /// <exception cref="ArgumentException">Thrown if data validation fails.</exception>
        internal static void AddOrder(int requesterId, BO.Order order)
        {
            // 1. Permission Check: Only the Admin is allowed to add new orders.
            if (requesterId != s_dal.Config.AdminID)
            {
                throw new BlValidationException("Access Denied: Only Admin can add new orders.");
            }

            // 2. Data Validation
            if (order == null) throw new ArgumentNullException(nameof(order));

            // Validate Name and Phone using existing helpers in CourierManager to avoid code duplication.
            CourierManager.TestValidName(order.CustomerName);
            CourierManager.TestValidPhone(order.CustomerPhone);

            // Validate Address presence
            if (string.IsNullOrWhiteSpace(order.Address))
            {
                throw new BlValidationException("Address is required.");
            }

            // 3. Calculate Coordinates (GeoCoding)
            // It is mandatory to resolve the address to Latitude/Longitude for future distance calculations.
            // We use the helper method from DeliveryManager.
            var coords = DeliveryManager.GetCoordinates(order.Address);
            if (coords == null)
            {
                throw new BlValidationException($"The address '{order.Address}' could not be found or verified.");
            }

            double? distance = CalculateAirDistance(coords.Value.lat, coords.Value.lon, s_dal.Config.Latitude, s_dal.Config.Longitude);

            if (distance > s_dal.Config.MaxRange)
                throw new BlValidationException(
                 "Order is outside the allowed delivery range");


            // 4. Map BO to DO (Create Data Object)
            DO.Order doOrder = new DO.Order
            {
                Id = 0, // DAL will generate the ID automatically (Auto-Increment)

                OrderType = (DO.OrderType)order.Type, // Enum mapping

                FullAddress = order.Address,

                // Calculated Coordinates (from Step 3)
                Latitude = coords.Value.lat,
                Longitude = coords.Value.lon,

                CustomerName = order.CustomerName,
                CustomerPhone = order.CustomerPhone,

                // Creation time based on System Clock (Not computer time) [cite: 1457]
                OrderDate = AdminManager.Now,

                Description = order.Description,

                // Mapping the weight. 
                // Assuming BO.Order has 'double? Weight' as we discussed.
                WeightVolume = order.Attributes
            };

            // 5. Save to Database (DAL)
            try
            {
                // Call the DAL to create the order.
                // Since the DAL method is void, we do not get the new ID back immediately.
                s_dal.Order.Create(doOrder);
            }
            catch (Exception ex)
            {
                // Wrap DAL exceptions in a generic logical exception or rethrow
                throw new Exception("Failed to save the order in the database.", ex);
            }
            Observers.NotifyListUpdated(); //stage 5
        }

        /// <summary>
        /// Marks a specific delivery as completed (Delivered).
        /// This action is performed by the courier via the "Main Courier Screen".
        /// </summary>
        /// <param name="requesterId">The ID of the user making the request (Must be the Courier).</param>
        /// <param name="courierId">The ID of the courier performing the delivery.</param>
        /// <param name="deliveryId">The ID of the delivery to complete.</param>
        internal static void CompleteOrderDelivery(int requesterId, int courierId, int deliveryId, BO.DeliveryEndType endType)
        {
            // 1. Validation: Verify the requester is the courier associated with the operation [cite: 1746]
            if (requesterId != courierId)
            {
                throw new BlSecurityException("Access Denied: You can only complete deliveries assigned to you.");
            }

            // 2. Retrieve the Delivery record from DAL
            DO.Delivery? delivery = s_dal.Delivery.Read(deliveryId);
            if (delivery == null)
            {
                throw new BlDoesNotExistException($"Delivery with ID {deliveryId} does not exist.");
            }

            // 3. Logical Validation: Ensure this delivery actually belongs to this courier [cite: 1746]
            if (delivery.CourierID != courierId)
            {
                throw new BlSecurityException("Data Mismatch: This delivery is not assigned to the requesting courier.");
            }

            // 4. Logical Validation: Ensure the delivery is not already closed
            if (delivery.EndTime != null)
            {
                throw new BlInvalidOperationException("This delivery has already been completed or closed.");
            }

            switch (endType)
            {
                case BO.DeliveryEndType.Delivered:
                case BO.DeliveryEndType.Refused:
                case BO.DeliveryEndType.NotAtHome:
                    break;

                case BO.DeliveryEndType.Cancelled:
                    throw new BlSecurityException("Action Denied: Cancellation ('Canceled') must be performed by a Manager.");

                case BO.DeliveryEndType.Failed:
                    throw new BlInvalidOperationException("Action Denied: 'Failed' status is a system state during creation, not a reportable outcome.");

                default:
                    throw new BlInvalidOperationException("Invalid delivery end type.");
            }

            DO.DeliveryEndType doEndType = (DO.DeliveryEndType)(int)endType;

            // 5. Update the Delivery entity [cite: 1746]
            // Set EndType to 'Delivered' and EndTime to the current Simulation Clock.
            DO.Delivery updatedDelivery = delivery with
            {
                DeliveryEndType = doEndType, // [cite: 1747]
                EndTime = AdminManager.Now // [cite: 1747]
            };

            // 6. Persist the update to the DAL
            try
            {
                s_dal.Delivery.Update(updatedDelivery);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to update delivery {deliveryId}.", ex);
            }
            Observers.NotifyItemUpdated(delivery.OrderID); //stage 5 - Notify Order changed (Delivered)
            Observers.NotifyListUpdated(); //stage 5
        }

        /// <summary>
        /// Implementation of the "Choose Order for Processing" action (AssignOrderToCourier).
        /// The function verifies that the courier is available (no active delivery), 
        /// that the order is available (Open), and creates a new delivery record.
        /// </summary>
        /// <param name="requesterId">ID of the requester (Must be the courier)</param>
        /// <param name="courierId">ID of the courier (Must match requester)</param>
        /// <param name="orderId">ID of the selected order</param>
        internal static void AssignOrderToCourier(int requesterId, int courierId, int orderId)
        {
            // 1. Permission Check: This action is intended for a courier choosing an order for themselves.
            // Therefore, the requester must be the courier.
            if (requesterId != courierId)
            {
                throw new BlSecurityException("Access Denied: You cannot assign an order to another courier.");
            }

            // 2. Basic Entity Verification
            DO.Courier? courier = s_dal.Courier.Read(courierId);
            if (courier == null)
                throw new BlDoesNotExistException($"Courier with ID {courierId} was not found.");

            DO.Order? order = s_dal.Order.Read(orderId);
            if (order == null)
                throw new BlDoesNotExistException($"Order with ID {orderId} was not found.");

            // 3. Critical Check: Is the courier already busy?
            // We search in the DAL for any delivery associated with this courier that has no EndTime yet.
            // If one exists, the courier cannot take a new order.
            var activeDelivery = s_dal.Delivery.ReadAll(d => d.CourierID == courierId && d.EndTime == null).FirstOrDefault();

            if (activeDelivery != null)
            {
                // Blocking the possibility of handling two orders simultaneously
                throw new BlInvalidOperationException("Action Blocked: You are currently handling another active order. You must complete it before choosing a new one.");
            }

            // 4. Order Status Check
            // Verify that no other courier snatched this order just now.
            BO.OrderStatus status = GetOrderStatus(orderId);
            if (status != BO.OrderStatus.Open)
            {
                throw new BlInvalidOperationException($"The order is not open for collection (Current Status: {status}). It may have been taken by another courier.");
            }

            // 5. Create the Delivery Object (DO)
            DO.Delivery newDelivery = new DO.Delivery
            {
                // ID is auto-generated in DAL
                OrderID = orderId,
                CourierID = courierId,

                // Set start time according to Simulation Clock
                StartTime = AdminManager.Now,

                // Initialize end fields to null (not yet finished)
                EndTime = null,
                DeliveryEndType = null,

                // Copy the vehicle type from the courier profile to the delivery record
                // (Essential for future travel time calculations)
                DeliveryType = courier.DeliveryType,

                // Actual distance will be calculated asynchronously in Stage 7.
                // For now, initialized to 0 or calculated synchronously if required.
                ActualDistance = DeliveryManager.GetActualDistance(
                    s_dal.Config.FullAddress,
                    order.FullAddress,
                    (BO.DeliveryType)courier.DeliveryType
                    )
               // ActualDistance = 10
            };

            // 6. Save to DAL
            try
            {
                s_dal.Delivery.Create(newDelivery);
            }
            catch (Exception ex)
            {
                throw new Exception("Error saving the delivery record to the database.", ex);
            }
            Observers.NotifyItemUpdated(orderId); //stage 5 - Notify Order changed (InProgress)
            Observers.NotifyListUpdated(); //stage 5
        }

        /// <summary>
        /// Retrieves the list of closed deliveries (history) for a specific courier.
        /// Supports filtering by Order Type and sorting by various fields.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the list (Must be the specific Courier or Admin).</param>
        /// <param name="courierId">The ID of the courier whose history is being retrieved.</param>
        /// <param name="filterType">Optional filter for Order Type (null means no filter).</param>
        /// <param name="sortBy">Optional sort field (null defaults to sorting by End Status).</param>
        /// <returns>A collection of BO.ClosedDeliveryInList objects.</returns>
        internal static IEnumerable<ClosedDeliveryInList> GetClosedDeliveries(int requesterId, int courierId, BO.OrderType? filterField, ClosedDeliveryInListSortBy? sortField)
        {
            // 1. Permission Check
            // A courier can only view their own history. Admin can view anyone's history.
            if (requesterId != s_dal.Config.AdminID && requesterId != courierId)
            {
                throw new BlSecurityException("Access Denied: You cannot view another courier's history.");
            }

            // 2. Retrieve Data from DAL
            // Fetch only deliveries that belong to this courier and are already closed (EndTime is not null).
            var closedDeliveriesDO = s_dal.Delivery.ReadAll(d => d.CourierID == courierId && d.EndTime != null);

            // 3. Projection (DO -> BO)
            var boDeliveries = from d in closedDeliveriesDO
                               let order = s_dal.Order.Read(d.OrderID)
                               // Ensure order exists (Data integrity check)
                               where order != null
                               select new BO.ClosedDeliveryInList
                               {
                                   DeliveryId = d.Id,
                                   OrderId = d.OrderID,
                                   OrderType = (BO.OrderType)order.OrderType,
                                   Address = order.FullAddress,
                                   DeliveryType = (BO.DeliveryType)d.DeliveryType,
                                   ActualDistance = d.ActualDistance, // The distance saved when the delivery was completed

                                   // Calculate total processing time: EndTime - StartTime
                                   // We are guaranteed EndTime is not null due to the filter in step 2.
                                   TotalTime = (d.EndTime!.Value - d.StartTime),

                                   // Map the End Status
                                   DeliveryEndType = (BO.DeliveryEndType)d.DeliveryEndType!
                               };

            // 4. Filtering
            // Apply filter only if a specific type was selected.
            if (filterField != null)
            {
                boDeliveries = boDeliveries.Where(d => d.OrderType == filterField);
            }

            // 5. Sorting
            // If no sort criterion is provided, default to sorting by Status.
            // Map the sort enum to the corresponding property
            switch (sortField)
            {
                case BO.ClosedDeliveryInListSortBy.DeliveryId:
                    return boDeliveries.OrderBy(d => d.DeliveryId);

                case BO.ClosedDeliveryInListSortBy.OrderId:
                    return boDeliveries.OrderBy(d => d.OrderId);

                case BO.ClosedDeliveryInListSortBy.OrderType:
                    return boDeliveries.OrderBy(d => d.OrderType);

                case BO.ClosedDeliveryInListSortBy.Address:
                    return boDeliveries.OrderBy(d => d.Address);

                case BO.ClosedDeliveryInListSortBy.DeliveryType:
                    return boDeliveries.OrderBy(d => d.DeliveryType);

                case BO.ClosedDeliveryInListSortBy.ActualDistance:
                    return boDeliveries.OrderBy(d => d.ActualDistance);

                case BO.ClosedDeliveryInListSortBy.TotalTime:
                    return boDeliveries.OrderBy(d => d.TotalTime);

                case BO.ClosedDeliveryInListSortBy.DeliveryEndType:
                    return boDeliveries.OrderBy(d => d.DeliveryEndType);

                default:
                    // Fallback to default sort
                    return boDeliveries.OrderBy(d => d.DeliveryEndType);
            }
        }

        /// <summary>
        /// Retrieves a list of open orders available for a specific courier to choose.
        /// Filters orders by status (Open) and by the courier's personal max distance (Air Distance).
        /// Calculates actual distance and estimated time based on the courier's vehicle type.
        /// </summary>
        /// <param name="requesterId">The ID of the user requesting the list (Must be the specific Courier).</param>
        /// <param name="courierId">The ID of the courier looking for orders.</param>
        /// <param name="filterType">Optional filter for Order Type.</param>
        /// <param name="sortBy">Optional sort field (Default: ScheduleStatus).</param>
        /// <returns>List of OpenOrderInList objects.</returns>
        internal static IEnumerable<OpenOrderInList> GetOpenOrdersForCourier(int requesterId, int courierId, BO.OrderType? filterField, OpenOrderInListSortBy? sortField)
        {
            // 1. Permission Check
            // Only the courier themselves can request their "potential orders" list.
            if (requesterId != courierId)
            {
                throw new BlSecurityException("Access Denied: You cannot view available orders for another courier.");
            }

            // 2. Retrieve Courier Data
            // We need the courier's MaxDistance and VehicleType for calculations.
            DO.Courier? courier = s_dal.Courier.Read(courierId);
            if (courier == null)
            {
                throw new BlDoesNotExistException($"Courier with ID {courierId} not found.");
            }

            // If MaxDeliveryDistance is null, we assume there is no limit (Infinite distance).
            double courierMaxDistance = courier.MaxDeliveryDistance ?? double.MaxValue;
            BO.DeliveryType vehicleType = (BO.DeliveryType)courier.DeliveryType;

            // 3. Retrieve All Orders
            IEnumerable<DO.Order> allOrders = s_dal.Order.ReadAll();

            // 4. Projection & Filtering (DO -> BO)
            // We use a query to filter and calculate complex fields.
            var openOrdersQuery = from o in allOrders
                                      // A. Calculate Status first to filter efficiently
                                  let status = GetOrderStatus(o.Id)

                                  // Filter: Only Open orders (Not handled by anyone yet, not closed)
                                  where status == BO.OrderStatus.Open

                                  // B. Calculate Air Distance (Required for initial filtering)
                                  let airDist = CalculateAirDistance(o.Latitude, o.Longitude, s_dal.Config.Latitude, s_dal.Config.Longitude)

                                  // C. Filter by Distance
                                  // The order must be within the courier's personal max distance relative to the company.
                                  where airDist <= courierMaxDistance

                                  // D. Calculate Max Delivery Time & Time Left
                                  let maxTime = GetMaxDeliveryTime(o.OrderDate)
                                  let timeLeft = GetTimeRemaining(maxTime)

                                  // E. Calculate Actual Distance (Travel Distance)
                                  // Note: In Stage 4 this is Sync. In Stage 7 this will be Async.
                                  // We use the helper from DeliveryManager to query external maps (OSRM/Google).
                                  let actualDist = DeliveryManager.GetActualDistance(s_dal.Config.FullAddress, o.FullAddress, vehicleType)

                                  // F. Calculate Estimated Time (TimeSpan)
                                  // Logic: Distance / Speed (based on vehicle type)
                                  let estimatedTime = CalculateTravelTime(actualDist, vehicleType)

                                  select new BO.OpenOrderInList
                                  {
                                      CourierId = courierId, // The ID of the courier looking at the list
                                      OrderId = o.Id,
                                      OrderType = (BO.OrderType)o.OrderType,
                                      Attributes = o.WeightVolume,
                                      Address = o.FullAddress,

                                      // Distance Data
                                      AirDistance = airDist,
                                      ActualDistance = actualDist, // Can be null if calculation fails

                                      // Time Data
                                      ActualEstimatedTime = estimatedTime, // Calculated travel time
                                      MaxDeliveryTime = maxTime,           // Deadline
                                      TimeLeft = timeLeft,                 // Time remaining until deadline

                                      // Statuses
                                      ScheduleStatus = GetScheduleStatus(o.Id) // Late / InRisk / OnTime
                                  };

            // 5. Apply Optional Filter (OrderType)
            if (filterField != null)
            {
                openOrdersQuery = openOrdersQuery.Where(o => o.OrderType == filterField);
            }

            // 6. Sorting
            // Default sort: By ScheduleStatus (Urgency: Late orders first)
            switch (sortField)
            {
                case BO.OpenOrderInListSortBy.CourierId:
                    return openOrdersQuery.OrderBy(o => o.CourierId);

                case BO.OpenOrderInListSortBy.OrderId:
                    return openOrdersQuery.OrderBy(o => o.OrderId);

                case BO.OpenOrderInListSortBy.OrderType:
                    return openOrdersQuery.OrderBy(o => o.OrderType);

                case BO.OpenOrderInListSortBy.Address:
                    return openOrdersQuery.OrderBy(o => o.Address);

                case BO.OpenOrderInListSortBy.AirDistance:
                    return openOrdersQuery.OrderBy(o => o.AirDistance);

                case BO.OpenOrderInListSortBy.ActualDistance:
                    return openOrdersQuery.OrderBy(o => o.ActualDistance);

                case BO.OpenOrderInListSortBy.ActualEstimatedTime:
                    return openOrdersQuery.OrderBy(o => o.ActualEstimatedTime);

                case BO.OpenOrderInListSortBy.ScheduleStatus:
                    return openOrdersQuery.OrderBy(o => o.ScheduleStatus);

                case BO.OpenOrderInListSortBy.TimeLeft:
                    return openOrdersQuery.OrderBy(o => o.TimeLeft);

                case BO.OpenOrderInListSortBy.MaxDeliveryTime:
                    return openOrdersQuery.OrderBy(o => o.MaxDeliveryTime);

                default:
                    return openOrdersQuery.OrderBy(o => o.ScheduleStatus);
            }
        }

        /// <summary>
        /// Helper method to calculate travel time based on distance and vehicle speed.
        /// Speeds are retrieved from the configuration.
        /// </summary>
        /// <param name="distanceKm">The actual distance in Kilometers.</param>
        /// <param name="vehicle">The type of vehicle used by the courier.</param>
        /// <returns>TimeSpan representing the travel duration, or null if distance is missing.</returns>
        internal static TimeSpan? CalculateTravelTime(double? distanceKm, BO.DeliveryType vehicle)
        {
            if (distanceKm == null) return null;

            double speed = 0;

            // Retrieve average speed from Config based on vehicle type
            switch (vehicle)
            {
                case BO.DeliveryType.Car: speed = s_dal.Config.AverageSpeedCar; break;
                case BO.DeliveryType.Motorcycle: speed = s_dal.Config.AverageSpeedMotorcycle; break;
                case BO.DeliveryType.Bicycle: speed = s_dal.Config.AverageSpeedBicycle; break;
                case BO.DeliveryType.Walking: speed = s_dal.Config.AverageSpeedWalking; break;
            }

            if (speed <= 0) return null; // Protect against division by zero

            // Logic: Time = Distance / Speed
            // Result is in Hours
            double hours = distanceKm.Value / speed;

            // Convert hours to TimeSpan
            return TimeSpan.FromHours(hours);
        }
    }
}
