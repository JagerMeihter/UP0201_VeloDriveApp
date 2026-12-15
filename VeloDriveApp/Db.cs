using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;

namespace VeloDriveApp
{
    /// <summary>
    /// Доступ к базе данных MS SQL Server.
    /// </summary>
    public static class Db
    {
        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["Db"].ConnectionString; }
        }

        private static SqlConnection Open()
        {
            SqlConnection connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        private static SqlCommand Command(SqlConnection connection, SqlTransaction transaction, string sql, params object[] parameters)
        {
            SqlCommand command = new SqlCommand(sql, connection, transaction);
            for (int i = 0; i < parameters.Length; i += 2)
            {
                command.Parameters.AddWithValue((string)parameters[i], parameters[i + 1] ?? DBNull.Value);
            }

            return command;
        }

        /// <summary>
        /// Проверяет логин и пароль. Возвращает пользователя или null, если данные неверны.
        /// </summary>
        public static UserInfo Authenticate(string login, string password)
        {
            using (SqlConnection connection = Open())
            {
                string sql = "SELECT u.UserId, u.FullName, r.RoleName, u.Password " +
                             "FROM [User] u JOIN Role r ON r.RoleId = u.RoleId WHERE u.Login = @login";
                using (SqlCommand command = Command(connection, null, sql, "@login", login))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        // SQL Server сравнивает строки без учёта регистра, поэтому пароль проверяем здесь
                        if (string.Equals(reader.GetString(3), password, StringComparison.Ordinal))
                        {
                            return new UserInfo
                            {
                                UserId = reader.GetInt32(0),
                                FullName = reader.GetString(1),
                                RoleName = reader.GetString(2)
                            };
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>Загружает все товары вместе с названиями справочников.</summary>
        public static List<Product> GetProducts()
        {
            List<Product> products = new List<Product>();
            Stopwatch timer = Stopwatch.StartNew();
            using (SqlConnection connection = Open())
            {
                string sql = "SELECT p.ProductId, p.Article, p.ProductName, p.UnitId, un.UnitName, p.Price, " +
                             "p.SupplierId, s.SupplierName, p.ManufacturerId, m.ManufacturerName, " +
                             "p.CategoryId, c.CategoryName, p.Discount, p.Stock, p.Description, p.Photo " +
                             "FROM Product p " +
                             "JOIN Unit un ON un.UnitId = p.UnitId " +
                             "JOIN Supplier s ON s.SupplierId = p.SupplierId " +
                             "JOIN Manufacturer m ON m.ManufacturerId = p.ManufacturerId " +
                             "JOIN Category c ON c.CategoryId = p.CategoryId " +
                             "ORDER BY p.ProductId";
                using (SqlCommand command = Command(connection, null, sql))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        products.Add(new Product
                        {
                            ProductId = reader.GetInt32(0),
                            Article = reader.GetString(1),
                            ProductName = reader.GetString(2),
                            UnitId = reader.GetInt32(3),
                            UnitName = reader.GetString(4),
                            Price = reader.GetDecimal(5),
                            SupplierId = reader.GetInt32(6),
                            SupplierName = reader.GetString(7),
                            ManufacturerId = reader.GetInt32(8),
                            ManufacturerName = reader.GetString(9),
                            CategoryId = reader.GetInt32(10),
                            CategoryName = reader.GetString(11),
                            Discount = reader.GetInt32(12),
                            Stock = reader.GetInt32(13),
                            Description = reader.IsDBNull(14) ? "" : reader.GetString(14),
                            Photo = reader.IsDBNull(15) ? null : reader.GetString(15)
                        });
                    }
                }
            }

            Debug.WriteLine("Загружено товаров: " + products.Count + " за " + timer.ElapsedMilliseconds + " мс");
            return products;
        }

        /// <summary>Возвращает справочник (таблица, поле кода, поле названия).</summary>
        public static List<Lookup> GetLookup(string table, string idColumn, string nameColumn)
        {
            List<Lookup> items = new List<Lookup>();
            using (SqlConnection connection = Open())
            {
                string sql = "SELECT " + idColumn + ", " + nameColumn + " FROM " + table + " ORDER BY " + nameColumn;
                using (SqlCommand command = Command(connection, null, sql))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new Lookup { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                    }
                }
            }

            return items;
        }

        /// <summary>Пользователи для выбора клиента заказа (с указанием роли).</summary>
        public static List<Lookup> GetUsers()
        {
            List<Lookup> items = new List<Lookup>();
            using (SqlConnection connection = Open())
            {
                string sql = "SELECT u.UserId, u.FullName + N' (' + r.RoleName + N')' " +
                             "FROM [User] u JOIN Role r ON r.RoleId = u.RoleId ORDER BY u.FullName";
                using (SqlCommand command = Command(connection, null, sql))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new Lookup { Id = reader.GetInt32(0), Name = reader.GetString(1) });
                    }
                }
            }

            return items;
        }

        /// <summary>Находит запись справочника по названию или создаёт новую.</summary>
        private static int GetOrCreate(SqlConnection connection, SqlTransaction transaction,
            string table, string idColumn, string nameColumn, string name)
        {
            string selectSql = "SELECT " + idColumn + " FROM " + table + " WHERE " + nameColumn + " = @name";
            object found = Command(connection, transaction, selectSql, "@name", name).ExecuteScalar();
            if (found != null)
            {
                return Convert.ToInt32(found);
            }

            string insertSql = "INSERT INTO " + table + " (" + nameColumn + ") VALUES (@name); " +
                               "SELECT CAST(SCOPE_IDENTITY() AS INT)";
            return Convert.ToInt32(Command(connection, transaction, insertSql, "@name", name).ExecuteScalar());
        }

        /// <summary>
        /// Сохраняет товар: добавляет новый (ProductId = 0) или обновляет существующий.
        /// </summary>
        public static void SaveProduct(Product product)
        {
            using (SqlConnection connection = Open())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int manufacturerId = GetOrCreate(connection, transaction, "Manufacturer", "ManufacturerId", "ManufacturerName", product.ManufacturerName);
                    int unitId = GetOrCreate(connection, transaction, "Unit", "UnitId", "UnitName", product.UnitName);
                    object[] values =
                    {
                        "@article", product.Article,
                        "@name", product.ProductName,
                        "@unit", unitId,
                        "@price", product.Price,
                        "@supplier", product.SupplierId,
                        "@manufacturer", manufacturerId,
                        "@category", product.CategoryId,
                        "@discount", product.Discount,
                        "@stock", product.Stock,
                        "@description", product.Description,
                        "@photo", product.Photo,
                        "@id", product.ProductId
                    };
                    if (product.ProductId == 0)
                    {
                        string insertSql = "INSERT INTO Product (Article, ProductName, UnitId, Price, SupplierId, ManufacturerId, " +
                                           "CategoryId, Discount, Stock, Description, Photo) " +
                                           "VALUES (@article, @name, @unit, @price, @supplier, @manufacturer, " +
                                           "@category, @discount, @stock, @description, @photo)";
                        Command(connection, transaction, insertSql, values).ExecuteNonQuery();
                    }
                    else
                    {
                        string updateSql = "UPDATE Product SET Article = @article, ProductName = @name, UnitId = @unit, " +
                                           "Price = @price, SupplierId = @supplier, ManufacturerId = @manufacturer, " +
                                           "CategoryId = @category, Discount = @discount, Stock = @stock, " +
                                           "Description = @description, Photo = @photo WHERE ProductId = @id";
                        Command(connection, transaction, updateSql, values).ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        /// <summary>Есть ли товар в каком-либо заказе (такой товар удалять нельзя).</summary>
        public static bool IsProductInOrder(int productId)
        {
            using (SqlConnection connection = Open())
            {
                object count = Command(connection, null, "SELECT COUNT(*) FROM OrderItem WHERE ProductId = @id", "@id", productId).ExecuteScalar();
                return Convert.ToInt32(count) > 0;
            }
        }

        public static void DeleteProduct(int productId)
        {
            using (SqlConnection connection = Open())
            {
                Command(connection, null, "DELETE FROM Product WHERE ProductId = @id", "@id", productId).ExecuteNonQuery();
            }
        }

        /// <summary>Загружает заказы вместе с составом (артикул, количество).</summary>
        public static List<Order> GetOrders()
        {
            List<Order> orders = new List<Order>();
            Dictionary<int, Order> byId = new Dictionary<int, Order>();
            using (SqlConnection connection = Open())
            {
                string orderSql = "SELECT o.OrderId, o.OrderDate, o.DeliveryDate, o.PickupPointId, pp.Address, " +
                                  "o.UserId, u.FullName, o.PickupCode, o.OrderStatusId, st.OrderStatusName " +
                                  "FROM [Order] o " +
                                  "JOIN PickupPoint pp ON pp.PickupPointId = o.PickupPointId " +
                                  "JOIN [User] u ON u.UserId = o.UserId " +
                                  "JOIN OrderStatus st ON st.OrderStatusId = o.OrderStatusId " +
                                  "ORDER BY o.OrderId";
                using (SqlCommand command = Command(connection, null, orderSql))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Order order = new Order
                        {
                            OrderId = reader.GetInt32(0),
                            OrderDate = reader.GetDateTime(1),
                            DeliveryDate = reader.GetDateTime(2),
                            PickupPointId = reader.GetInt32(3),
                            Address = reader.GetString(4),
                            UserId = reader.GetInt32(5),
                            ClientName = reader.GetString(6),
                            PickupCode = reader.GetInt32(7),
                            OrderStatusId = reader.GetInt32(8),
                            StatusName = reader.GetString(9),
                            Composition = ""
                        };
                        orders.Add(order);
                        byId[order.OrderId] = order;
                    }
                }

                string itemSql = "SELECT oi.OrderId, p.Article, oi.Quantity FROM OrderItem oi " +
                                 "JOIN Product p ON p.ProductId = oi.ProductId ORDER BY oi.OrderId, p.ProductId";
                using (SqlCommand command = Command(connection, null, itemSql))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Order order = byId[reader.GetInt32(0)];
                        string part = reader.GetString(1) + ", " + reader.GetInt32(2);
                        order.Composition = order.Composition.Length == 0 ? part : order.Composition + ", " + part;
                    }
                }
            }

            return orders;
        }

        /// <summary>Следующий код получения заказа.</summary>
        private static int NextPickupCode(SqlConnection connection, SqlTransaction transaction)
        {
            object max = Command(connection, transaction, "SELECT MAX(PickupCode) FROM [Order]").ExecuteScalar();
            return max == null || max == DBNull.Value ? 901 : Convert.ToInt32(max) + 1;
        }

        /// <summary>
        /// Сохраняет заказ и его состав в одной транзакции.
        /// Если артикул не найден, выбрасывает InvalidOperationException с понятным текстом.
        /// </summary>
        public static void SaveOrder(Order order, List<KeyValuePair<string, int>> items)
        {
            using (SqlConnection connection = Open())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    if (order.OrderId == 0)
                    {
                        string insertSql = "INSERT INTO [Order] (OrderDate, DeliveryDate, PickupPointId, UserId, PickupCode, OrderStatusId) " +
                                           "VALUES (@orderDate, @deliveryDate, @pickup, @user, @code, @status); " +
                                           "SELECT CAST(SCOPE_IDENTITY() AS INT)";
                        int code = NextPickupCode(connection, transaction);
                        order.OrderId = Convert.ToInt32(Command(connection, transaction, insertSql,
                            "@orderDate", order.OrderDate, "@deliveryDate", order.DeliveryDate,
                            "@pickup", order.PickupPointId, "@user", order.UserId,
                            "@code", code, "@status", order.OrderStatusId).ExecuteScalar());
                    }
                    else
                    {
                        string updateSql = "UPDATE [Order] SET OrderDate = @orderDate, DeliveryDate = @deliveryDate, " +
                                           "PickupPointId = @pickup, UserId = @user, OrderStatusId = @status WHERE OrderId = @id";
                        Command(connection, transaction, updateSql,
                            "@orderDate", order.OrderDate, "@deliveryDate", order.DeliveryDate,
                            "@pickup", order.PickupPointId, "@user", order.UserId,
                            "@status", order.OrderStatusId, "@id", order.OrderId).ExecuteNonQuery();
                        Command(connection, transaction, "DELETE FROM OrderItem WHERE OrderId = @id", "@id", order.OrderId).ExecuteNonQuery();
                    }

                    foreach (KeyValuePair<string, int> item in items)
                    {
                        object productId = Command(connection, transaction, "SELECT ProductId FROM Product WHERE Article = @article", "@article", item.Key).ExecuteScalar();
                        if (productId == null)
                        {
                            throw new InvalidOperationException("Товар с артикулом " + item.Key + " не найден в базе данных.");
                        }

                        Command(connection, transaction,
                            "INSERT INTO OrderItem (OrderId, ProductId, Quantity) VALUES (@order, @product, @quantity)",
                            "@order", order.OrderId, "@product", Convert.ToInt32(productId), "@quantity", item.Value).ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        /// <summary>Удаляет заказ (состав удаляется каскадом).</summary>
        public static void DeleteOrder(int orderId)
        {
            using (SqlConnection connection = Open())
            {
                Command(connection, null, "DELETE FROM [Order] WHERE OrderId = @id", "@id", orderId).ExecuteNonQuery();
            }
        }
    }
}
