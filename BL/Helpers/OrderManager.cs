
using BO;
using DalApi;

namespace Helpers
{
    internal static class OrderManager
    {
        private static IDal s_dal = Factory.Get; //stage 4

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
                throw new Exception($"Order with ID {orderId} does not exist");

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
                throw new ArgumentException("Latitude and Longitude of company cannot be null");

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
                throw new Exception($"Order with ID {orderId} does not exist");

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


        ///// <summary>
        ///// Retrieves a full Logical Order object (BO).
        ///// Uses helper methods to populate calculated properties.
        ///// </summary>
        ///// <param name="orderId">Order ID</param>
        ///// <returns>BO.Order object</returns>
        //internal static BO.Order GetOrder(int orderId)
        //{
        //    // 1. Get DO entity
        //    DO.Order? doOrder = s_dal.Order.Read(orderId);
        //    if (doOrder == null)
        //        throw new BO.BlDoesNotExistException($"Order {orderId} not found");

        //    // 2. Calculate dynamic statuses
        //    BO.OrderStatus status = GetOrderStatus(orderId);
        //    BO.ScheduleStatus scheduleStatus = GetScheduleStatus(orderId);

        //    // 3. Build and return BO entity
        //    return new BO.Order()
        //    {
        //        Id = doOrder.Id,
        //        CustomerName = doOrder.CustomerName,
        //        CustomerEmail = doOrder.CustomerEmail,
        //        CustomerAddress = doOrder.CustomerAddress,
        //        OrderDate = doOrder.OrderDate,

        //        // Calculated fields:
        //        Status = status,
        //        ScheduleStatus = scheduleStatus,

        //        // Static fields (example):
        //        PaymentStatus = BO.PaymentStatus.Paid, // Assumed or read from DO if exists

        //        // Note: If BO.Order contains a list of items/deliveries, populate them here as well
        //        // Deliveries = .

        //    }
        //}     
    }
}
