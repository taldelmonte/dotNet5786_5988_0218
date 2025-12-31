using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PL
{
    // Class that generates a collection of Order Statuses (used for filtering the Order list)
    internal class OrderStatusCollection : IEnumerable
    {
        // Retrieve all values from the OrderStatus Enum and cast them to an IEnumerable collection
        static readonly IEnumerable<BO.OrderStatus> s_enums =
            (Enum.GetValues(typeof(BO.OrderStatus)) as IEnumerable<BO.OrderStatus>)!;

        public IEnumerator GetEnumerator() => s_enums.GetEnumerator();
    }

    // Class that generates a collection of Delivery Types (used for filtering the Courier list)
    internal class DeliveryTypeCollection : IEnumerable
    {
        static readonly IEnumerable<BO.DeliveryType> s_enums =
            (Enum.GetValues(typeof(BO.DeliveryType)) as IEnumerable<BO.DeliveryType>)!;

        public IEnumerator GetEnumerator() => s_enums.GetEnumerator();
    }

    // Class that generates a collection of Order Types (used for filtering the Order list)
    internal class OrderTypeCollection : IEnumerable
    {
        static readonly IEnumerable<BO.OrderType> s_enums =
            (Enum.GetValues(typeof(BO.OrderType)) as IEnumerable<BO.OrderType>)!;

        public IEnumerator GetEnumerator() => s_enums.GetEnumerator();
    }
}
