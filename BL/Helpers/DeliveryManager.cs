using BO;
using DalApi;
using DO;
using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using System.Collections.Concurrent;

namespace Helpers
{
    internal static class DeliveryManager
    {
        private static IDal s_dal = Factory.Get; //stage 4

        // Static HTTP client for reuse across requests
        private static readonly HttpClient client = new HttpClient();

        private const string API_KEY = "AIzaSyCUHFOXbnASFJSrky7YC5SiU7nzluudoWw";

        private static readonly ConcurrentDictionary<string, double?> _distanceCache = new();

        /// <summary>
        /// Calculates the Actual Distance (Travel Distance) between two addresses using an external API (OSRM).
        /// The calculation is synchronous as required in Stage 4.
        /// </summary>
        /// <param name="addressFrom">Source address (Company address)</param>
        /// <param name="addressTo">Destination address (Customer address)</param>
        /// <param name="vehicleType">The courier's vehicle type, affecting the route profile.</param>
        /// <returns>Distance in kilometers, or null if calculation fails.</returns>
        internal static async Task<double?> GetActualDistance(string addressFrom, string addressTo, BO.DeliveryType vehicleType)
        {
            string cacheKey = $"{addressFrom}|{addressTo}|{vehicleType}";
            if (_distanceCache.TryGetValue(cacheKey, out double? cachedDistance))
            {
                return cachedDistance;
            }

            try
            {
                string mode = vehicleType switch
                {
                    BO.DeliveryType.Car => "driving",
                    BO.DeliveryType.Motorcycle => "driving", 
                    BO.DeliveryType.Bicycle => "bicycling",
                    BO.DeliveryType.Walking => "walking",
                    _ => "driving"
                };

                string url = $"https://maps.googleapis.com/maps/api/directions/json?origin={addressFrom}&destination={addressTo}&mode={mode}&key={API_KEY}";

                string jsonResponse = await client.GetStringAsync(url);

                using JsonDocument doc = JsonDocument.Parse(jsonResponse);
                JsonElement root = doc.RootElement;

                if (root.GetProperty("status").GetString() == "OK")
                {
                    var routes = root.GetProperty("routes");
                    if (routes.GetArrayLength() > 0)
                    {
                        var legs = routes[0].GetProperty("legs");
                        if (legs.GetArrayLength() > 0)
                        {
                            double distanceMeters = legs[0].GetProperty("distance").GetProperty("value").GetDouble();
                            double distanceKm = distanceMeters / 1000.0;

                            _distanceCache.TryAdd(cacheKey, distanceKm);
                            return distanceKm;
                        }
                    }
                }
            }
            catch
            {
                return null;
            }

            return null;
        }

   
        internal static async Task<Tuple<double, double>?> GetCoordinates(string address)
        {
            try
            {
                string url = $"https://maps.googleapis.com/maps/api/geocode/json?address={address}&key={API_KEY}";
                string jsonResponse = await client.GetStringAsync(url);

                using JsonDocument doc = JsonDocument.Parse(jsonResponse);
                JsonElement root = doc.RootElement;

                if (root.GetProperty("status").GetString() == "OK")
                {
                    var results = root.GetProperty("results");
                    if (results.GetArrayLength() > 0)
                    {
                        var location = results[0].GetProperty("geometry").GetProperty("location");
                        double lat = location.GetProperty("lat").GetDouble();
                        double lng = location.GetProperty("lng").GetDouble();
                        return new Tuple<double, double>(lat, lng);
                    }
                }
            }
            catch { }
            return null;
        }

        internal static DateTime GetExpectedDeliveryTime(DateTime startTime, double? actualDist, DO.DeliveryType deliveryType)
        {
            // Check if actual distance is null
            if (actualDist == null)
                // Throwing a generic exception as requested (since custom exceptions are not ready yet)
                throw new BlCalculationException("Cannot calculate expected delivery time: Actual distance is missing (null).");

            double speed = 0;
            lock (AdminManager.BlMutex)
            {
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

        ///// <summary>
        ///// Validates the address details from the API.
        ///// This version includes a more robust check for Hebrew city names like Tel Aviv.
        ///// </summary>
        //private static void ValidateAddressDetails(XElement place, string originalAddress)
        //{
        //    string type = place.Attribute("type")?.Value ?? "";
        //    string classAttr = place.Attribute("class")?.Value ?? "";

        //    // 1. Check for POIs first
        //    bool isSpecificPOI = classAttr == "aeroway" || type == "aerodrome" ||
        //                         classAttr == "amenity" || type == "university" ||
        //                         type == "school" || type == "hospital" ||
        //                         classAttr == "building" || classAttr == "railway";

        //    if (isSpecificPOI) return;

        //    // 2. Street address validation
        //    bool hasRoadApi = place.Descendants().Any(e => e.Name.LocalName == "road" || e.Name.LocalName == "street");

        //    if (hasRoadApi)
        //    {
        //        if (!originalAddress.Any(char.IsDigit))
        //            throw new BlValidationException("House number is missing. Please provide a Street and Number.");

        //        if (!originalAddress.Contains(","))
        //            throw new BlValidationException("Format error. Please separate the Street and City with a comma.");

        //        // --- Improved City Extraction ---
        //        var addressParts = originalAddress.Split(',')
        //                                          .Select(p => p.Trim())
        //                                          .Where(p => !string.IsNullOrEmpty(p))
        //                                          .ToList();

        //        string userCityPart = "";
        //        if (addressParts.Count >= 2)
        //        {
        //            string last = addressParts.Last();
        //            // If it ends with "Israel", the city is the part before it. 
        //            // Otherwise, it's the last part.
        //            if (last == "ישראל" || last.Equals("israel", StringComparison.OrdinalIgnoreCase))
        //            {
        //                userCityPart = addressParts.Count >= 3 ? addressParts[addressParts.Count - 2] : addressParts[0];
        //            }
        //            else
        //            {
        //                userCityPart = last;
        //            }
        //        }

        //        // Get city name from API
        //        var cityElement = place.Descendants().FirstOrDefault(e =>
        //            e.Name.LocalName == "city" || e.Name.LocalName == "town" ||
        //            e.Name.LocalName == "village" || e.Name.LocalName == "municipality");

        //        string apiCityName = cityElement?.Value ?? "";

        //        if (string.IsNullOrEmpty(apiCityName))
        //            throw new BlValidationException("The address was found, but no associated City was identified.");

        //        // --- Robust Comparison ---
        //        string cleanUserCity = NormalizeCityName(userCityPart);
        //        string cleanApiCity = NormalizeCityName(apiCityName);

        //        // We use ToLower and check if one contains the other to bridge "Tel Aviv" vs "Tel Aviv-Yafo"
        //        if (!cleanApiCity.Contains(cleanUserCity) && !cleanUserCity.Contains(cleanApiCity))
        //        {
        //            throw new BlValidationException($"City mismatch. You typed '{userCityPart.Trim()}', but the location was found in '{apiCityName}'. Please verify the address.");
        //        }

        //        return;
        //    }

        //    throw new BlValidationException("Address not recognized. Please provide: Street, Number, and City.");
        //}

        /// <summary>
        /// A "Super-Normalize" function that removes ANY character that isn't a letter or digit.
        /// This handles hidden Unicode characters (like LRM/RLM) and all types of punctuation.
        /// </summary>
        //private static string NormalizeCityName(string input)
        //{
        //    if (string.IsNullOrEmpty(input)) return "";

        //    // Keep only letters and digits (removes spaces, hyphens, quotes, and hidden marks)
        //    char[] arr = input.Where(c => char.IsLetterOrDigit(c)).ToArray();
        //    return new string(arr).ToLower();
        //}
    }
}
