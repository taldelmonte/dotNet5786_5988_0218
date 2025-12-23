using BlApi;
using BO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlTest
{
    internal class Program
    {
        // גישה לשכבת ה-BL
        static readonly IBl s_bl = BlApi.Factory.Get();




        static void Main(string[] args)
        {
            Console.ForegroundColor = ConsoleColor.White;
            while (true)
            {
                Console.Clear();
                Console.WriteLine("========================================");
                Console.WriteLine("      BL TEST SYSTEM - MAIN MENU");
                Console.WriteLine("========================================");
                Console.WriteLine("1. Admin Functions (Clock, Config, Init)");
                Console.WriteLine("2. Courier Functions (CRUD, Login)");
                Console.WriteLine("3. Order Functions (ALL METHODS)");
                Console.WriteLine("0. Exit");
                Console.WriteLine("========================================");
                Console.Write("Enter choice: ");

                string? choice = Console.ReadLine();
                try
                {
                    switch (choice)
                    {
                        case "1": AdminMenu(); break;
                        case "2": CourierMenu(); break;
                        case "3": OrderMenu(); break;
                        case "0": return;
                        default: Console.WriteLine("Invalid choice."); break;
                    }
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"\n[ERROR] An unexpected error occurred: {ex.Message}");
                    Console.ResetColor();
                    WaitForUser();
                }
            }
        }

        #region Admin Menu
        static void AdminMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("--- ADMIN IMPLEMENTATION TEST ---");
                Console.WriteLine("1. InitializeDB (Load data via DAL)");
                Console.WriteLine("2. ResetDB (Clear all data)");
                Console.WriteLine("3. GetClock");
                Console.WriteLine("4. ForwardClock");
                Console.WriteLine("5. GetConfig");
                Console.WriteLine("0. Back to Main Menu");
                Console.ResetColor();
                Console.Write("Choose: ");

                string? choice = Console.ReadLine();
                try
                {
                    switch (choice)
                    {
                        case "1":
                            Console.WriteLine("Initializing DB...");
                            s_bl.Admin.InitializeDB();
                            Console.WriteLine("[V] Done.");
                            break;
                        case "2":
                            Console.Write("Are you sure? (y/n): ");
                            if (Console.ReadLine() == "y")
                            {
                                s_bl.Admin.ResetDB();
                                Console.WriteLine("[V] Database Reset.");
                            }
                            break;
                        case "3":
                            Console.WriteLine($"Current System Clock: {s_bl.Admin.GetClock()}");
                            break;
                        case "4":
                            Console.WriteLine("Choose Unit: 1=Minute, 2=Hour, 3=Day, 4=Month, 5=Year");
                            int u = int.Parse(Console.ReadLine() ?? "0");
                            TimeUnit unit = u switch { 1 => TimeUnit.Minute, 2 => TimeUnit.Hour, 3 => TimeUnit.Day, 4 => TimeUnit.Month, 5 => TimeUnit.Year, _ => TimeUnit.Minute };
                            s_bl.Admin.ForwardClock(unit);
                            Console.WriteLine($"[V] Clock forwarded. New time: {s_bl.Admin.GetClock()}");
                            break;
                        case "5":
                            var conf = s_bl.Admin.GetConfig();
                            PrintObject(conf);
                            break;
                        case "0": return;
                    }
                }
                catch (Exception ex) { HandleError(ex); }

                if (choice != "0") WaitForUser();
            }
        }
        #endregion

        #region Courier Menu
        static void CourierMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("--- COURIER IMPLEMENTATION TEST ---");
                Console.WriteLine("1. AddCourier");
                Console.WriteLine("2. GetCourier (Single)");
                Console.WriteLine("3. GetCouriers (List)");
                Console.WriteLine("4. UpdateCourier");
                Console.WriteLine("5. DeleteCourier");
                Console.WriteLine("6. Login (Check Password)");
                Console.WriteLine("0. Back");
                Console.ResetColor();
                Console.Write("Choose: ");

                string? choice = Console.ReadLine();
                try
                {
                    switch (choice)
                    {
                        case "1":
                            Console.WriteLine("Enter Courier ID to add:");

                            Courier cToAdd = new Courier()
                            { 
                                Id = ReadInt("ID: ") 
                            };
                            Console.WriteLine("Enter details for new Courier:");
                            cToAdd.Name = ReadString("Name: ");
                            cToAdd.Email = ReadString("Email: ");
                            cToAdd.Phone = ReadString("Phone: ");
                            cToAdd.Password = ReadString("Password: ");
                            cToAdd.MaxDistance = ReadDouble("Max Distance: ");
                            cToAdd.DeliveryType = ReadEnum<DeliveryType>("Delivery Type (0=Car, 1=Moto, 2=Bike, 3=Walk): ");
                            cToAdd.IsActive = true;

                            Console.WriteLine("Enter your ID:"); 
                            int inputId;

                            if (int.TryParse(Console.ReadLine(), out inputId))
                            {
                                try
                                {
                                    // שולחים את ה-ID שהמשתמש הזין
                                    s_bl.Courier.AddCourier(inputId, cToAdd);
                                    Console.WriteLine("Courier added successfully!");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "2":
                            // 1. קודם נשאל איזה שליח רוצים לראות
                            Console.WriteLine("Enter Courier ID to view:");
                            int idToGet;

                            // בדיקה שהקלט תקין עבור השליח המבוקש
                            if (int.TryParse(Console.ReadLine(), out idToGet))
                            {
                                // 2. עכשיו נשאל מי מבקש את המידע (בשביל האימות ב-BL)
                                Console.WriteLine("Enter your ID (for authorization):");
                                int requesterId;

                                // בדיקה שהקלט תקין עבור המזהה של המשתמש
                                if (int.TryParse(Console.ReadLine(), out requesterId))
                                {
                                    try
                                    {
                                        // שולחים ל-BL: מי המבקש (requesterId) ומי השליח המבוקש (idToGet)
                                        var c = s_bl.Courier.GetCourier(requesterId, idToGet);
                                        PrintObject(c);
                                    }
                                    catch (Exception ex)
                                    {
                                        // ה-BL יזרוק שגיאה אם ה-requesterId הוא לא המנהל וגם לא השליח עצמו
                                        Console.WriteLine($"Error: {ex.Message}");
                                    }
                                }
                                else
                                {
                                    Console.WriteLine("Invalid ID format for authorization.");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid Courier ID format.");
                            }
                            break;

                        case "3":
                            Console.WriteLine("Enter your ID to view list:");
                            int listRequesterId;
                            if (int.TryParse(Console.ReadLine(), out listRequesterId))
                            {
                                try
                                {
                                    // אנחנו שולחים את ה-ID שהוקלד.
                                    // הפרמטרים null, null הם כי ב-BL הפונקציה מצפה גם לסינון ומיון (אופציונליים)
                                    var list = s_bl.Courier.GetCouriers(listRequesterId);

                                    Console.WriteLine($"Found {list.Count()} couriers:");
                                    foreach (var item in list)
                                    {
                                        Console.WriteLine($" - {item.Id}: {item.Name} ({item.DeliveryType})");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    // כאן תיתפס השגיאה אם ה-ID אינו של מנהל
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "4":
                            Console.WriteLine("Update Courier (Note: Enter ID of existing courier):");
                            Courier cToUpd = new Courier()
                            {
                                Id = ReadInt("ID: ")
                            };
                            cToUpd.Name = ReadString("New Name: ");
                            cToUpd.Email = ReadString("New Email: ");
                            cToUpd.Phone = ReadString("New Phone: ");
                            cToUpd.Password = ReadString("New Password: ");
                            cToUpd.MaxDistance = ReadDouble("New Max Distance: ");
                            cToUpd.DeliveryType = ReadEnum<DeliveryType>("New Delivery Type: ");

                            // תיקון: שואלים את המשתמש
                            Console.Write("Is Active? (y/n): ");
                            cToUpd.IsActive = (Console.ReadLine() == "y");

                            Console.WriteLine("Enter your ID:");
                            int updtRequesterId;

                            if (int.TryParse(Console.ReadLine(), out updtRequesterId))
                            {
                                try
                                {
                                    // שולחים את ה-ID שהמשתמש הזין
                                    s_bl.Courier.UpdateCourier(updtRequesterId, cToUpd);
                                    Console.WriteLine("Courier updated successfully!");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "5":
                            Console.WriteLine("Enter Courier ID to delete:");
                            int courierIdToDelete;

                            // התיקון: הוספתי את הקליטה של ה-ID שרוצים למחוק
                            if (int.TryParse(Console.ReadLine(), out courierIdToDelete))
                            {
                                // רק אם הקליטה הראשונה הצליחה, ממשיכים לבקש אישור מנהל
                                Console.WriteLine("Enter your ID:");
                                int DeleteRequesterId;

                                if (int.TryParse(Console.ReadLine(), out DeleteRequesterId))
                                {
                                    try
                                    {
                                        // עכשיו שני המשתנים מלאים בערכים ואפשר לשלוח אותם
                                        s_bl.Courier.DeleteCourier(DeleteRequesterId, courierIdToDelete);
                                        Console.WriteLine("Courier deleted successfully!");
                                    }
                                    catch (Exception ex)
                                    {
                                        Console.WriteLine($"Error: {ex.Message}");
                                    }
                                }
                                else
                                {
                                    Console.WriteLine("Invalid ID format (Manager ID).");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid Courier ID format.");
                            }
                            break;

                        case "6":
                            int loginId = ReadInt("Login ID: ");
                            string loginPass = ReadString("Password: ");
                            var role = s_bl.Courier.Login(loginId, loginPass);
                            Console.WriteLine($"[V] Login Success! Role is: {role}");
                            break;

                        case "0": return;
                    }
                }
                catch (Exception ex) { HandleError(ex); }
                if (choice != "0") WaitForUser();
            }
        }
        #endregion

        #region Order Menu
        static void OrderMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("--- ORDER IMPLEMENTATION TEST (Full) ---");
                Console.WriteLine("1. AddOrder");
                Console.WriteLine("2. GetOrder (Details)");
                Console.WriteLine("3. GetOrders (All)");
                Console.WriteLine("4. UpdateOrder");
                Console.WriteLine("5. DeleteOrder");
                Console.WriteLine("6. AssignOrderToCourier");
                Console.WriteLine("7. CompleteOrderDelivery");
                Console.WriteLine("8. GetOrderStatus");
                Console.WriteLine("9. GetOpenOrdersForCourier");
                Console.WriteLine("10. CancelOrder");
                Console.WriteLine("11. GetOrdersSummary");
                Console.WriteLine("12. GetClosedDeliveries");
                Console.WriteLine("0. Back");
                Console.ResetColor();
                Console.Write("Choose: ");

                string? choice = Console.ReadLine();
                try
                {
                    switch (choice)
                    {
                        case "1": // AddOrder
                                  // יצירת אובייקט חדש (ה-ID הוא 0 אוטומטית, לא צריך לגעת בו)
                            BO.Order oToAdd = new BO.Order();

                            Console.WriteLine("Enter details for new Order:");

                            // --- קליטת נתוני חובה ---
                            // שימי לב: השתמשתי ב-Address לפי המחלקה ששלחת
                            oToAdd.Address = ReadString("Address (City, Street): ");
                            oToAdd.CustomerName = ReadString("Customer Name: ");
                            oToAdd.CustomerPhone = ReadString("Customer Phone: ");

                            // --- קליטת נתונים נוספים (היו חסרים לך קודם) ---
                            // קליטת סוג הזמנה (Enum)
                            // הערה: ודאי שיש לך פונקציית עזר ReadEnum, או שתשתמשי ב-TryParse פשוט
                            Console.WriteLine("Enter Order Type (Standard/Express...):");
                            string typeInput = Console.ReadLine();
                            if (Enum.TryParse(typeof(BO.OrderType), typeInput, out var result))
                            {
                                oToAdd.Type = (BO.OrderType)result;
                            }
                            else
                            {
                                oToAdd.Type = BO.OrderType.Standard; // ברירת מחדל אם הקלט שגוי
                            }

                            // קליטת מספרים (אופציונלי)
                            // אם אין לך ReadDouble, אפשר להשתמש ב-double.TryParse בדומה ל-int
                            Console.WriteLine("Enter Attributes (Weight/Volume) [Optional]:");
                            double attrVal;
                            if (double.TryParse(Console.ReadLine(), out attrVal))
                            {
                                oToAdd.Attributes = attrVal;
                            }

                            // קליטת טקסט חופשי (אופציונלי)
                            oToAdd.Description = ReadString("Description [Optional]: ");


                            // --- שליחה ל-BL ---
                            // כאן אנחנו מבקשים את ה-ID של המנהל שמבצע את ההוספה
                            Console.WriteLine("Enter Manager ID to authorize adding:");
                            int mgrId;
                            if (int.TryParse(Console.ReadLine(), out mgrId))
                            {
                                try
                                {
                                    // שולחים ל-BL את המזהה של המנהל ואת ההזמנה שיצרנו
                                    s_bl.Order.AddOrder(mgrId, oToAdd);
                                    Console.WriteLine("[V] Order Added Successfully.");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid Manager ID.");
                            }

                            break;

                        case "2": // GetOrder
                                  // 1. קולטים את מספר ההזמנה שרוצים לראות
                            int oId = ReadInt("Enter Order ID: ");

                            // 2. מבקשים מהמשתמש להזדהות (כדי שה-BL יבדוק הרשאות)
                            Console.WriteLine("Enter your ID (for permission check):");
                            int requesterId;

                            if (int.TryParse(Console.ReadLine(), out requesterId))
                            {
                                try
                                {
                                    // שולחים: מי המבקש (requesterId) ואיזו הזמנה רוצים (oId)
                                    var o = s_bl.Order.GetOrder(requesterId, oId);
                                    PrintObject(o);
                                }
                                catch (Exception ex)
                                {
                                    // תופס שגיאות כמו "הזמנה לא קיימת" או "אין לך הרשאה"
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "3": // GetOrders
                            Console.WriteLine("Enter Admin ID to view list:");
                            int listRequesterId; // שם ייחודי למשתנה

                            if (int.TryParse(Console.ReadLine(), out listRequesterId))
                            {
                                try
                                {
                                    // שולחים את ה-ID, ושלושה null-ים עבור פרמטרים אופציונליים של סינון ומיון
                                    // שימי לב: השתמשתי בשם GetOrdersList לפי מה ששלחת ב-BL.
                                    // אם בממשק (IOrder) זה נקרא GetOrders, תשני את השם בהתאם.
                                    var oList = s_bl.Order.GetOrders(listRequesterId, null, null, null);

                                    Console.WriteLine($"Total Orders: {oList.Count()}");
                                    foreach (var item in oList)
                                    {
                                        // שימי לב שב-OrderInList המאפיין הוא OrderId ולא Id
                                        Console.WriteLine($"ID: {item.OrderId} | Status: {item.Status} | {item.OrderType}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "4": // UpdateOrder
                            Console.WriteLine("Enter Order ID to update:");

                            // תיקון 1: יצירת האובייקט עם ה-ID בתוך האתחול (בגלל ה-init)
                            BO.Order oUpd = new BO.Order
                            {
                                Id = ReadInt("ID: ")
                            };

                            Console.WriteLine("Enter new details:");
                            oUpd.CustomerName = ReadString("Name: ");

                            // תיקון 2: השם הנכון הוא Address ולא CustomerAddress
                            oUpd.Address = ReadString("Address: ");

                            // תיקון 3: מחקתי את CustomerEmail כי הוא לא קיים ב-BO.Order

                            oUpd.CustomerPhone = ReadString("Phone: ");

                            // קליטת סוג הזמנה (אם יש לך ReadEnum - תשתמשי בו, אחרת כך:)
                            Console.WriteLine("Enter Order Type (Standard/Express...):");
                            if (Enum.TryParse(typeof(BO.OrderType), Console.ReadLine(), out var typeResult))
                            {
                                oUpd.Type = (BO.OrderType)typeResult;
                            }

                            // קליטת מאפיינים
                            double attrValUpdate;
                            Console.Write("Attributes (Weight/Vol): ");
                            if (double.TryParse(Console.ReadLine(), out attrValUpdate))
                            {
                                oUpd.Attributes = attrValUpdate;
                            }

                            // תיקון 4: החלפת ADMIN_ID בבקשת מזהה מהמשתמש
                            Console.WriteLine("Enter Manager ID to authorize update:");
                            int updRequesterId;
                            if (int.TryParse(Console.ReadLine(), out updRequesterId))
                            {
                                try
                                {
                                    s_bl.Order.UpdateOrder(updRequesterId, oUpd);
                                    Console.WriteLine("[V] Order Updated.");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "5": // DeleteOrder
                            int delId = ReadInt("Order ID to Delete: ");

                            // בקשת זיהוי מנהל
                            Console.WriteLine("Enter Manager ID to authorize deletion:");
                            int delRequesterId;

                            if (int.TryParse(Console.ReadLine(), out delRequesterId))
                            {
                                try
                                {
                                    // שליחת המזהה של המבקש + המזהה של ההזמנה למחיקה
                                    s_bl.Order.DeleteOrder(delRequesterId, delId);
                                    Console.WriteLine("[V] Order Deleted.");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "6": // AssignOrderToCourier
                                  // קליטת הנתונים לפעולה
                            int courierIdToAssign = ReadInt("Enter Courier ID: ");
                            int orderIdToAssign = ReadInt("Enter Order ID: ");

                            // בקשת זיהוי מנהל
                            Console.WriteLine("Enter Manager ID to authorize assignment:");
                            int assignRequesterId;

                            if (int.TryParse(Console.ReadLine(), out assignRequesterId))
                            {
                                try
                                {
                                    // סדר הפרמטרים: מזהה המנהל, מזהה השליח, מזהה ההזמנה
                                    // (לפי מה שמופיע בתמונה ששלחת)
                                    s_bl.Order.AssignOrderToCourier(assignRequesterId, courierIdToAssign, orderIdToAssign);
                                    Console.WriteLine("[V] Order Assigned Successfully.");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "7": // CompleteOrderDelivery
                            int cId = ReadInt("Performing Courier ID: ");
                            int dId = ReadInt("Delivery ID (from order details): ");
                            s_bl.Order.CompleteOrderDelivery(cId, cId, dId);
                            Console.WriteLine("[V] Delivery Completed.");
                            break;

                        case "8": // GetOrderStatus
                            int statId = ReadInt("Order ID: ");

                            try
                            {
                                var status = s_bl.Order.GetOrderStatus(statId);

                                // הדפסת הסטטוס
                                Console.WriteLine($"Order Status: {status}");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error: {ex.Message}");
                            }
                            break;

                        case "9": // GetOpenOrdersForCourier
                                  // 1. קלט: עבור איזה שליח מחפשים הזמנות פתוחות?
                            int cForOpen = ReadInt("Courier ID to find orders for: ");

                            // 2. קלט: מי מבקש את המידע? (לצורך אימות הרשאה)
                            Console.WriteLine("Enter your ID (for permission check):");
                            int openOrderRequesterId;

                            if (int.TryParse(Console.ReadLine(), out openOrderRequesterId))
                            {
                                try
                                {
                                    // שולחים 4 פרמטרים:
                                    // 1. המזהה של המבקש
                                    // 2. המזהה של השליח
                                    // 3+4. null עבור סינון ומיון (אופציונליים)
                                    var openOrders = s_bl.Order.GetOpenOrdersForCourier(openOrderRequesterId, cForOpen, null, null);

                                    Console.WriteLine($"Found {openOrders.Count()} orders suitable for courier {cForOpen}:");

                                    foreach (var item in openOrders)
                                    {
                                        // שימי לב: תוודאי שבמחלקה OpenOrderInList יש מאפיין בשם Address.
                                        // אם השם שונה (למשל CustomerAddress), תשני כאן בהתאם.
                                        Console.WriteLine($" - Order {item.OrderId} at {item.Address}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "10": // CancelOrder
                            int cancelId = ReadInt("Order ID to Cancel: ");

                            // בקשת זיהוי מנהל לביצוע הביטול
                            Console.WriteLine("Enter Manager ID to authorize cancellation:");
                            int cancelRequesterId;

                            if (int.TryParse(Console.ReadLine(), out cancelRequesterId))
                            {
                                try
                                {
                                    s_bl.Order.CancelOrder(cancelRequesterId, cancelId);
                                    Console.WriteLine("[V] Order Cancelled.");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "11": // GetOrdersSummary
                                   // בקשת זיהוי מנהל לצפייה בדו"ח
                            Console.WriteLine("Enter Admin ID to view summary:");
                            int summaryRequesterId;

                            if (int.TryParse(Console.ReadLine(), out summaryRequesterId))
                            {
                                try
                                {
                                    Console.WriteLine("Fetching Orders Summary Matrix...");
                                    // שליחת ה-ID שהוקלד
                                    int[,] summary = s_bl.Order.GetOrdersSummary(summaryRequesterId);

                                    // הדפסת המטריצה
                                    Console.WriteLine("\nSummary Table:");
                                    int rows = summary.GetLength(0);
                                    int cols = summary.GetLength(1);

                                    for (int i = 0; i < rows; i++)
                                    {
                                        Console.Write($"Row {i}: ");
                                        for (int j = 0; j < cols; j++)
                                        {
                                            Console.Write($"{summary[i, j]}\t");
                                        }
                                        Console.WriteLine();
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "12": // GetClosedDeliveries
                            int cClosed = ReadInt("Courier ID: ");

                            // בקשת זיהוי (מנהל או השליח עצמו)
                            Console.WriteLine("Enter your ID (for permission check):");
                            int closedRequesterId;

                            if (int.TryParse(Console.ReadLine(), out closedRequesterId))
                            {
                                try
                                {
                                    // הפרמטרים: המזהה של המבקש, המזהה של השליח שרוצים לראות, ושני null לסינון/מיון
                                    var closedDeliveries = s_bl.Order.GetClosedDeliveries(closedRequesterId, cClosed, null, null);

                                    Console.WriteLine($"Closed Deliveries for Courier {cClosed}:");
                                    foreach (var d in closedDeliveries)
                                    {
                                        // שימי לב: השתמשתי בשמות המאפיינים כפי שהם בדרך כלל ב-BO (כמו DeliveryId)
                                        // אם השמות אצלך שונים (למשל Id), תשני בהתאם
                                        Console.WriteLine($" - DelID: {d.DeliveryId}, Order: {d.OrderId}, Status: {d.DeliveryEndType}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error: {ex.Message}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid ID format.");
                            }
                            break;

                        case "0": return;
                    }
                }
                catch (Exception ex) { HandleError(ex); }
                if (choice != "0") WaitForUser();
            }
        }
        #endregion

        #region Helpers
        static int ReadInt(string msg)
        {
            int result;
            do
            {
                Console.Write(msg);
                // מנסים לקלוט. אם הצליח - יוצאים מהלולאה ומחזירים את המספר.
            } while (!int.TryParse(Console.ReadLine(), out result));

            return result;
        }

        static double ReadDouble(string msg)
        {
            double result;
            do
            {
                Console.Write(msg);
            } while (!double.TryParse(Console.ReadLine(), out result));

            return result;
        }

        static string ReadString(string msg)
        {
            Console.Write(msg);
            return Console.ReadLine() ?? "";
        }

        static T ReadEnum<T>(string msg) where T : struct
        {
            T result;
            do
            {
                Console.Write(msg);
            } while (!Enum.TryParse<T>(Console.ReadLine(), out result));

            return result;
        }

        static void HandleError(Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"ERROR: {ex.Message}");
            Console.ResetColor();
        }

        static void WaitForUser()
        {
            Console.WriteLine("\nPress Enter to continue...");
            Console.ReadLine();
        }

        static void PrintObject(object? obj)
        {
            if (obj == null) { Console.WriteLine("Object is null."); return; }
            Console.WriteLine($"--- Details of {obj.GetType().Name} ---");
            foreach (var prop in obj.GetType().GetProperties())
            {
                var val = prop.GetValue(obj);
                if (val is System.Collections.IEnumerable list && !(val is string))
                    Console.WriteLine($"{prop.Name}: [List/Collection]");
                else
                    Console.WriteLine($"{prop.Name}: {val}");
            }
            Console.WriteLine("----------------------------------");
        }
        #endregion
    }
}

