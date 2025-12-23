using BO;
using DalApi;
using DO;
using System.Globalization;
using System.Xml.Linq;

namespace Helpers
{
    internal static class DeliveryManager
    {
        private static IDal s_dal = Factory.Get; //stage 4

        // Static HTTP client for reuse across requests
        private static readonly HttpClient client = new HttpClient();

        /// <summary>
        /// Calculates the Actual Distance (Travel Distance) between two addresses using an external API (OSRM).
        /// The calculation is synchronous as required in Stage 4.
        /// </summary>
        /// <param name="addressFrom">Source address (Company address)</param>
        /// <param name="addressTo">Destination address (Customer address)</param>
        /// <param name="vehicleType">The courier's vehicle type, affecting the route profile.</param>
        /// <returns>Distance in kilometers, or null if calculation fails.</returns>
        internal static double? GetActualDistance(string addressFrom, string addressTo, BO.DeliveryType vehicleType)
        {
            try
            {
                // 1. Get coordinates (Latitude/Longitude) for the source address
                var coordsFrom = GetCoordinates(addressFrom);
                if (coordsFrom == null) return null;

                // 2. Get coordinates (Latitude/Longitude) for the destination address
                var coordsTo = GetCoordinates(addressTo);
                if (coordsTo == null) return null;

                // 3. Determine routing profile based on vehicle type [Requirement: Specific grouping]
                string profile;

                switch (vehicleType)
                {
                    // Requirement: Car and Motorcycle share the same "Driving" route logic.
                    case BO.DeliveryType.Car:
                    case BO.DeliveryType.Motorcycle:
                        profile = "driving";
                        break;

                    // Requirement: Bicycle and Walking (Foot) share the same "Walking" route logic.
                    // (Note: OSRM has 'bike', but requirements state they should be calculated as the same)
                    case BO.DeliveryType.Bicycle:
                    case BO.DeliveryType.Walking: // Assuming enum is named Foot or Walking
                        profile = "walking";
                        break;

                    default:
                        // Fallback for any unknown type
                        profile = "walking";
                        break;
                }

                // 4. Build the routing request URL (OSRM Router)
                // Format: /route/v1/{profile}/{lon1},{lat1};{lon2},{lat2}
                string url = $"http://router.project-osrm.org/route/v1/{profile}/{coordsFrom.Value.lon},{coordsFrom.Value.lat};{coordsTo.Value.lon},{coordsTo.Value.lat}?overview=false";

                // 5. Send synchronous network request
                // Using .Result forces the thread to wait for the response (Sync over Async), as required for Stage 4.
                string jsonResponse = client.GetStringAsync(url).Result;

                // 6. Manual Parsing of the JSON response to extract "distance"
                // Logic searches for the key "distance" and extracts the numeric value following it.
                int distIndex = jsonResponse.IndexOf("distance");
                if (distIndex == -1) return null;

                // "distance":1234.5  -> Skip 10 chars ("distance":)
                int start = distIndex + 10;

                // Find the end of the number (comma or closing brace)
                int end = jsonResponse.IndexOf(",", start);
                if (end == -1) end = jsonResponse.IndexOf("}", start);

                if (end == -1) return null; // Parsing error

                string distStr = jsonResponse.Substring(start, end - start);

                // Parse the string to double (Meters) and convert to Kilometers
                if (double.TryParse(distStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double meters))
                {
                    return meters / 1000.0; // Convert Meters to KM
                }

                return null;
            }
            catch (Exception)
            {
                // Return null in case of network error, timeout, or parsing failure
                // The system handles null by marking the delivery as "Failed" if needed later.
                return null;
            }
        }

        /// <summary>
        /// Private helper method for Geocoding (converting Address to Coordinates).
        /// Uses OSM's Nominatim service.
        /// </summary>
        internal static (double lat, double lon)? GetCoordinates(string address)
        {
            try
            {
                // Construct URL for Nominatim API
                string url = $"https://nominatim.openstreetmap.org/search?q={address}&format=xml&polygon=1&addressdetails=1";

                // Nominatim requires a User-Agent header to identify the application
                if (!client.DefaultRequestHeaders.Contains("User-Agent"))
                    client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (dotnet-student-project)");

                // Send synchronous request (.Result)
                var response = client.GetAsync(url).Result;
                if (!response.IsSuccessStatusCode) return null;

                // Parse XML response
                var xmlContent = response.Content.ReadAsStringAsync().Result;
                XElement xml = XElement.Parse(xmlContent);

                // Get the first result element
                XElement? place = xml.Element("place");
                if (place == null) return null;

                // Extract lat/lon attributes
                double lat = double.Parse(place.Attribute("lat")!.Value, CultureInfo.InvariantCulture);
                double lon = double.Parse(place.Attribute("lon")!.Value, CultureInfo.InvariantCulture);

                return (lat, lon);
            }
            catch (Exception)
            {
                return null;
            }
        }

        internal static DateTime GetExpectedDeliveryTime(DateTime startTime, double? actualDist, DO.DeliveryType deliveryType)
        {
            // Check if actual distance is null
            if (actualDist == null)
                // Throwing a generic exception as requested (since custom exceptions are not ready yet)
                throw new BlCalculationException("Cannot calculate expected delivery time: Actual distance is missing (null).");

            double speed = 0;

            // Retrieve the average speed from the configuration based on the vehicle type
            switch (deliveryType)
            {
                case DO.DeliveryType.Car:
                    speed = s_dal.Config.AverageSpeedCar;
                    break;
                case DO.DeliveryType.Motorcycle:
                    speed = s_dal.Config.AverageSpeedMotorcycle;
                    break;
                case DO.DeliveryType.Bicycle:
                    speed = s_dal.Config.AverageSpeedBicycle;
                    break;
                case DO.DeliveryType.Walking:
                    speed = s_dal.Config.AverageSpeedWalking;
                    break;
            }

            // Calculation formula: Time = Distance / Speed
            if (speed > 0)
            {
                double travelHours = actualDist.Value / speed;
                return startTime.AddHours(travelHours);
            }

            // Fallback if speed is invalid (0 or negative)
            // You might want to throw here as well if speed 0 is considered a data error
            throw new BlCalculationException("Cannot calculate expected delivery time: Speed is invalid (0 or less).");
        }
    }
}
