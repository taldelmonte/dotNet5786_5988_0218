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
                string encodedAddress = Uri.EscapeDataString(address);
                string url = $"https://nominatim.openstreetmap.org/search?q={encodedAddress}&format=xml&polygon=1&addressdetails=1";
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
                if (place == null)
                    throw new BlValidationException($"The address '{address}' was not found.");

                //Detailed Validation Logic
                ValidateAddressDetails(place, address);


                // Extract lat/lon attributes
                double lat = double.Parse(place.Attribute("lat")!.Value, CultureInfo.InvariantCulture);
                double lon = double.Parse(place.Attribute("lon")!.Value, CultureInfo.InvariantCulture);

                return (lat, lon);
            }
            catch (BlValidationException)
            {
                // Re-throw validation exceptions to be caught by the UI/Logical layer
                throw;
            }
            catch (Exception ex)
            {
                // For other technical errors, return null or handle accordingly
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

        /// <summary>
        /// Validates the address details from the API.
        /// This version includes a more robust check for Hebrew city names like Tel Aviv.
        /// </summary>
        private static void ValidateAddressDetails(XElement place, string originalAddress)
        {
            string type = place.Attribute("type")?.Value ?? "";
            string classAttr = place.Attribute("class")?.Value ?? "";

            // 1. Check for POIs first
            bool isSpecificPOI = classAttr == "aeroway" || type == "aerodrome" ||
                                 classAttr == "amenity" || type == "university" ||
                                 type == "school" || type == "hospital" ||
                                 classAttr == "building" || classAttr == "railway";

            if (isSpecificPOI) return;

            // 2. Street address validation
            bool hasRoadApi = place.Descendants().Any(e => e.Name.LocalName == "road" || e.Name.LocalName == "street");

            if (hasRoadApi)
            {
                if (!originalAddress.Any(char.IsDigit))
                    throw new BlValidationException("House number is missing. Please provide a Street and Number.");

                if (!originalAddress.Contains(","))
                    throw new BlValidationException("Format error. Please separate the Street and City with a comma.");

                // --- Improved City Extraction ---
                var addressParts = originalAddress.Split(',')
                                                  .Select(p => p.Trim())
                                                  .Where(p => !string.IsNullOrEmpty(p))
                                                  .ToList();

                string userCityPart = "";
                if (addressParts.Count >= 2)
                {
                    string last = addressParts.Last();
                    // If it ends with "Israel", the city is the part before it. 
                    // Otherwise, it's the last part.
                    if (last == "ישראל" || last.Equals("israel", StringComparison.OrdinalIgnoreCase))
                    {
                        userCityPart = addressParts.Count >= 3 ? addressParts[addressParts.Count - 2] : addressParts[0];
                    }
                    else
                    {
                        userCityPart = last;
                    }
                }

                // Get city name from API
                var cityElement = place.Descendants().FirstOrDefault(e =>
                    e.Name.LocalName == "city" || e.Name.LocalName == "town" ||
                    e.Name.LocalName == "village" || e.Name.LocalName == "municipality");

                string apiCityName = cityElement?.Value ?? "";

                if (string.IsNullOrEmpty(apiCityName))
                    throw new BlValidationException("The address was found, but no associated City was identified.");

                // --- Robust Comparison ---
                string cleanUserCity = NormalizeCityName(userCityPart);
                string cleanApiCity = NormalizeCityName(apiCityName);

                // We use ToLower and check if one contains the other to bridge "Tel Aviv" vs "Tel Aviv-Yafo"
                if (!cleanApiCity.Contains(cleanUserCity) && !cleanUserCity.Contains(cleanApiCity))
                {
                    throw new BlValidationException($"City mismatch. You typed '{userCityPart.Trim()}', but the location was found in '{apiCityName}'. Please verify the address.");
                }

                return;
            }

            throw new BlValidationException("Address not recognized. Please provide: Street, Number, and City.");
        }

        /// <summary>
        /// A "Super-Normalize" function that removes ANY character that isn't a letter or digit.
        /// This handles hidden Unicode characters (like LRM/RLM) and all types of punctuation.
        /// </summary>
        private static string NormalizeCityName(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";

            // Keep only letters and digits (removes spaces, hyphens, quotes, and hidden marks)
            char[] arr = input.Where(c => char.IsLetterOrDigit(c)).ToArray();
            return new string(arr).ToLower();
        }
    }
}
