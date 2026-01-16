using BO;
using DalApi;
using DO;
using System.Globalization;
using System.Text.Json;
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
                // 1. קבלת קואורדינטות (כולל בדיקת תקינות כתובת)
                var coordsFrom = GetCoordinates(addressFrom);
                if (coordsFrom == null) return null; // הכתובת לא נמצאה או לא הייתה מלאה

                var coordsTo = GetCoordinates(addressTo);
                if (coordsTo == null) return null;

                // 2. קביעת פרופיל נסיעה נכון ל-OSRM
                string profile;
                switch (vehicleType)
                {
                    case BO.DeliveryType.Car:
                    case BO.DeliveryType.Motorcycle:
                        profile = "driving";
                        break;
                    case BO.DeliveryType.Bicycle:
                        profile = "cycling"; // פרופיל ייעודי לאופניים
                        break;
                    case BO.DeliveryType.Walking:
                        profile = "walking"; // פרופיל הליכה (במקום foot שלא קיים)
                        break;
                    default:
                        profile = "driving";
                        break;
                }

                // 3. בניית ה-URL
                // שימי לב: OSRM מקבל קודם Longitude ואז Latitude
                string url = $"http://router.project-osrm.org/route/v1/{profile}/{coordsFrom.Value.lon},{coordsFrom.Value.lat};{coordsTo.Value.lon},{coordsTo.Value.lat}?overview=false";

                // 4. הוספת User-Agent (חובה לפי מדיניות Nominatim/OSM)
                if (!client.DefaultRequestHeaders.Contains("User-Agent"))
                {
                    client.DefaultRequestHeaders.Add("User-Agent", "DeliverySystemProject/1.0");
                }

                // 5. שליחת בקשה סינכרונית (כפי שנדרש בשלב 4)
                var response = client.GetAsync(url).Result;

                if (!response.IsSuccessStatusCode)
                    return null;

                string jsonResponse = response.Content.ReadAsStringAsync().Result;

                // 6. פירסור התשובה בצורה בטוחה
                using (JsonDocument doc = JsonDocument.Parse(jsonResponse))
                {
                    // בדיקה אם חזר מסלול
                    if (doc.RootElement.TryGetProperty("routes", out JsonElement routes) && routes.GetArrayLength() > 0)
                    {
                        var route = routes[0];
                        if (route.TryGetProperty("distance", out JsonElement distanceElement))
                        {
                            double meters = distanceElement.GetDouble();
                            return meters / 1000.0; // המרה לקילומטרים
                        }
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                // הדפסה לחלון ה-Output לצורך דיבאג
                System.Diagnostics.Debug.WriteLine($"Error in GetActualDistance: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// פונקציית עזר להמרת כתובת לקואורדינטות.
        /// כוללת ולידציה שהכתובת היא ברמת רחוב ולא עיר כללית.
        /// </summary>
        internal static (double lat, double lon)? GetCoordinates(string address)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(address)) return null;

                // הוספנו addressdetails=1 כדי לקבל פירוט על סוג המקום (רחוב/עיר)
                string encodedAddress = Uri.EscapeDataString(address);
                string url = $"https://nominatim.openstreetmap.org/search?q={encodedAddress}&format=json&polygon=1&addressdetails=1&limit=1";

                if (!client.DefaultRequestHeaders.Contains("User-Agent"))
                    client.DefaultRequestHeaders.Add("User-Agent", "DeliverySystemProject/1.0");

                var response = client.GetAsync(url).Result;
                if (!response.IsSuccessStatusCode) return null;

                string jsonContent = response.Content.ReadAsStringAsync().Result;

                using (JsonDocument doc = JsonDocument.Parse(jsonContent))
                {
                    // אם חזרה רשימה ריקה - הכתובת לא קיימת
                    if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
                        return null;

                    var firstResult = doc.RootElement[0];

                    // --- בדיקת כתובת מלאה (התיקון החשוב) ---
                    // אנחנו בודקים אם הכתובת מכילה רכיב של רחוב
                    bool isSpecificAddress = false;

                    if (firstResult.TryGetProperty("address", out JsonElement addressDetails))
                    {
                        // בודקים אם קיים שדה שמעיד על רחוב או מספר בית
                        if (addressDetails.TryGetProperty("road", out _) ||       // רחוב
                            addressDetails.TryGetProperty("street", out _) ||     // רחוב (וריאציה)
                            addressDetails.TryGetProperty("pedestrian", out _) || // מדרחוב
                            addressDetails.TryGetProperty("house_number", out _)) // מספר בית
                        {
                            isSpecificAddress = true;
                        }
                    }

                    // אם לא מצאנו רחוב (למשל המשתמש כתב רק "פתח תקווה") - נחזיר null
                    if (!isSpecificAddress)
                    {
                        System.Diagnostics.Debug.WriteLine($"Address '{address}' rejected: Not specific enough (missing street/road).");
                        return null;
                    }

                    // חילוץ הקואורדינטות
                    if (firstResult.TryGetProperty("lat", out JsonElement latEl) &&
                        firstResult.TryGetProperty("lon", out JsonElement lonEl))
                    {
                        // Nominatim מחזיר את המספרים כמחרוזות
                        if (double.TryParse(latEl.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double lat) &&
                            double.TryParse(lonEl.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double lon))
                        {
                            return (lat, lon);
                        }
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetCoordinates: {ex.Message}");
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
