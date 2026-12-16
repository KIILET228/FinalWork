using System.Data;
using Microsoft.Data.SqlClient;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Data;

public class AppRepository
{
    public User? FindUserByLogin(string login)
    {
        const string sql = """
            SELECT u.UserId, u.LastName, u.FirstName, u.MiddleName, u.Login, r.RoleName
            FROM dbo.Users AS u
            INNER JOIN dbo.Roles AS r ON r.RoleId = u.RoleId
            WHERE u.Login = @Login;
            """;

        using var connection = Database.OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Login", SqlDbType.NVarChar, 50).Value = login;
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public List<User> GetUsers()
    {
        const string sql = """
            SELECT u.UserId, u.LastName, u.FirstName, u.MiddleName, u.Login, r.RoleName
            FROM dbo.Users AS u
            INNER JOIN dbo.Roles AS r ON r.RoleId = u.RoleId
            ORDER BY u.LastName, u.FirstName, u.MiddleName;
            """;

        var users = new List<User>();
        using var connection = Database.OpenConnection();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(ReadUser(reader));
        }

        return users;
    }

    private static User ReadUser(SqlDataReader reader) => new()
    {
        UserId = reader.GetInt32(0),
        LastName = reader.GetString(1),
        FirstName = reader.GetString(2),
        MiddleName = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
        Login = reader.GetString(4),
        RoleName = reader.GetString(5)
    };

    public List<Category> GetCategories()
    {
        const string sql = "SELECT CategoryId, CategoryName FROM dbo.Categories ORDER BY CategoryName;";

        var categories = new List<Category>();
        using var connection = Database.OpenConnection();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            categories.Add(new Category
            {
                CategoryId = reader.GetInt32(0),
                CategoryName = reader.GetString(1)
            });
        }

        return categories;
    }

    public List<Product> GetProducts(DateTime calculationDate, int? productId = null)
    {
        const string sql = """
            SELECT p.ProductId, p.Name, p.Manufacturer, p.Description, p.Composition, p.Price, p.ImageFileName,
                   c.CategoryId, c.CategoryName, s.SubcategoryId, s.SubcategoryName,
                   ISNULL(st.TotalQuantity, 0) AS TotalQuantity,
                   CAST(CASE WHEN EXISTS (
                       SELECT 1
                       FROM dbo.OrderItems AS oi
                       INNER JOIN dbo.Orders AS o ON o.OrderId = oi.OrderId
                       WHERE oi.ProductId = p.ProductId
                         AND o.OrderDate >= @PrevMonthStart
                         AND o.OrderDate < @CurrentMonthStart
                   ) THEN 1 ELSE 0 END AS BIT) AS HasOrdersInPreviousMonth
            FROM dbo.Products AS p
            INNER JOIN dbo.Subcategories AS s ON s.SubcategoryId = p.SubcategoryId
            INNER JOIN dbo.Categories AS c ON c.CategoryId = s.CategoryId
            LEFT JOIN (
                SELECT si.ProductId, SUM(si.Quantity) AS TotalQuantity
                FROM dbo.StockItems AS si
                GROUP BY si.ProductId
            ) AS st ON st.ProductId = p.ProductId
            WHERE (@ProductId IS NULL OR p.ProductId = @ProductId)
            ORDER BY p.Name;
            """;

        var (prevMonthStart, currentMonthStart) = PriceCalculator.GetPreviousMonthRange(calculationDate);
        var products = new List<Product>();

        using var connection = Database.OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PrevMonthStart", SqlDbType.DateTime2).Value = prevMonthStart;
        command.Parameters.Add("@CurrentMonthStart", SqlDbType.DateTime2).Value = currentMonthStart;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId.HasValue ? productId.Value : DBNull.Value;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            products.Add(new Product
            {
                ProductId = reader.GetInt32(0),
                Name = reader.GetString(1),
                Manufacturer = reader.GetString(2),
                Description = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                Composition = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                Price = reader.GetDecimal(5),
                ImageFileName = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                CategoryId = reader.GetInt32(7),
                CategoryName = reader.GetString(8),
                SubcategoryId = reader.GetInt32(9),
                SubcategoryName = reader.GetString(10),
                TotalQuantity = reader.GetInt32(11),
                HasOrdersInPreviousMonth = reader.GetBoolean(12)
            });
        }

        return products;
    }

    public Product? GetProduct(int productId) =>
        GetProducts(DateTime.Today, productId).FirstOrDefault();

    public List<SizeStockItem> GetStockItems(int productId)
    {
        const string sql = """
            SELECT si.SizeId, sz.SizeValue, si.Quantity
            FROM dbo.StockItems AS si
            INNER JOIN dbo.Sizes AS sz ON sz.SizeId = si.SizeId
            WHERE si.ProductId = @ProductId
            ORDER BY sz.SizeValue;
            """;

        var items = new List<SizeStockItem>();
        using var connection = Database.OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new SizeStockItem
            {
                SizeId = reader.GetInt32(0),
                SizeValue = reader.GetDecimal(1),
                Quantity = reader.GetInt32(2)
            });
        }

        return items;
    }

    public int GetAvailableQuantity(int productId, int sizeId)
    {
        const string sql = """
            SELECT ISNULL((
                SELECT si.Quantity
                FROM dbo.StockItems AS si
                WHERE si.ProductId = @ProductId AND si.SizeId = @SizeId
            ), 0);
            """;

        using var connection = Database.OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
        command.Parameters.Add("@SizeId", SqlDbType.Int).Value = sizeId;
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public List<OrderSummary> GetOrders()
    {
        const string sql = """
            SELECT o.OrderId, o.OrderDate, o.CustomerId,
                   LTRIM(RTRIM(u.LastName + N' ' + u.FirstName + N' ' + ISNULL(u.MiddleName, N''))) AS CustomerFullName,
                   COUNT(oi.OrderItemId) AS PositionsCount,
                   ISNULL(SUM(oi.Quantity), 0) AS TotalQuantity,
                   CAST(ISNULL(SUM(CAST(oi.Quantity AS DECIMAL(18,2)) * oi.UnitPrice), 0) AS DECIMAL(18,2)) AS TotalSum
            FROM dbo.Orders AS o
            INNER JOIN dbo.Users AS u ON u.UserId = o.CustomerId
            LEFT JOIN dbo.OrderItems AS oi ON oi.OrderId = o.OrderId
            GROUP BY o.OrderId, o.OrderDate, o.CustomerId, u.LastName, u.FirstName, u.MiddleName
            ORDER BY o.OrderDate DESC, o.OrderId DESC;
            """;

        var orders = new List<OrderSummary>();
        using var connection = Database.OpenConnection();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            orders.Add(new OrderSummary
            {
                OrderId = reader.GetInt32(0),
                OrderDate = reader.GetDateTime(1),
                CustomerId = reader.GetInt32(2),
                CustomerFullName = reader.GetString(3),
                PositionsCount = reader.GetInt32(4),
                TotalQuantity = reader.GetInt32(5),
                TotalSum = reader.GetDecimal(6)
            });
        }

        return orders;
    }

    public OrderDetails? GetOrderDetails(int orderId)
    {
        const string headerSql = """
            SELECT o.OrderId, o.OrderDate, o.CustomerId,
                   LTRIM(RTRIM(u.LastName + N' ' + u.FirstName + N' ' + ISNULL(u.MiddleName, N''))) AS CustomerFullName
            FROM dbo.Orders AS o
            INNER JOIN dbo.Users AS u ON u.UserId = o.CustomerId
            WHERE o.OrderId = @OrderId;
            """;

        const string itemsSql = """
            SELECT oi.OrderItemId, oi.OrderId, oi.ProductId, p.Name, p.Manufacturer,
                   oi.SizeId, sz.SizeValue, oi.Quantity, oi.UnitPrice
            FROM dbo.OrderItems AS oi
            INNER JOIN dbo.Products AS p ON p.ProductId = oi.ProductId
            INNER JOIN dbo.Sizes AS sz ON sz.SizeId = oi.SizeId
            WHERE oi.OrderId = @OrderId
            ORDER BY oi.OrderItemId;
            """;

        using var connection = Database.OpenConnection();
        OrderDetails? details = null;

        using (var headerCommand = new SqlCommand(headerSql, connection))
        {
            headerCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
            using var reader = headerCommand.ExecuteReader();
            if (reader.Read())
            {
                details = new OrderDetails
                {
                    OrderId = reader.GetInt32(0),
                    OrderDate = reader.GetDateTime(1),
                    CustomerId = reader.GetInt32(2),
                    CustomerFullName = reader.GetString(3)
                };
            }
        }

        if (details == null)
        {
            return null;
        }

        using (var itemsCommand = new SqlCommand(itemsSql, connection))
        {
            itemsCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
            using var reader = itemsCommand.ExecuteReader();
            while (reader.Read())
            {
                details.Items.Add(new OrderItemDetails
                {
                    OrderItemId = reader.GetInt32(0),
                    OrderId = reader.GetInt32(1),
                    ProductId = reader.GetInt32(2),
                    ProductName = reader.GetString(3),
                    Manufacturer = reader.GetString(4),
                    SizeId = reader.GetInt32(5),
                    SizeValue = reader.GetDecimal(6),
                    Quantity = reader.GetInt32(7),
                    UnitPrice = reader.GetDecimal(8)
                });
            }
        }

        return details;
    }

    public int CreateOrder(int customerId, IReadOnlyCollection<CartItem> items, DateTime orderDate)
    {
        if (items.Count == 0)
        {
            throw new OrderValidationException(
                "Заказ должен содержать хотя бы одну товарную позицию. Добавьте товар из каталога и повторите подтверждение заказа.");
        }

        ValidateItems(items);

        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            int orderId;
            using (var orderCommand = new SqlCommand(
                       "INSERT INTO dbo.Orders (OrderDate, CustomerId) OUTPUT INSERTED.OrderId VALUES (@OrderDate, @CustomerId);",
                       connection, transaction))
            {
                orderCommand.Parameters.Add("@OrderDate", SqlDbType.DateTime2).Value = orderDate.Date;
                orderCommand.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                orderId = Convert.ToInt32(orderCommand.ExecuteScalar());
            }

            foreach (var item in items)
            {
                var stock = GetStockForUpdate(connection, transaction, item.ProductId, item.SizeId);
                if (stock < item.Quantity)
                {
                    throw new OrderValidationException(BuildInsufficientStockMessage(item, Math.Max(stock, 0), item.Quantity));
                }

                UpdateStock(connection, transaction, item.ProductId, item.SizeId, stock - item.Quantity);
                InsertOrderItem(connection, transaction, orderId, item);
            }

            transaction.Commit();
            return orderId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void UpdateOrder(int orderId, DateTime newOrderDate, IReadOnlyCollection<CartItem> newItems)
    {
        if (newItems.Count == 0)
        {
            throw new OrderValidationException(
                "Заказ должен содержать хотя бы одну товарную позицию. Добавьте товар из каталога или отмените редактирование.");
        }

        ValidateItems(newItems);

        var newByKey = new Dictionary<(int ProductId, int SizeId), CartItem>();
        foreach (var item in newItems)
        {
            var key = (item.ProductId, item.SizeId);
            if (!newByKey.TryAdd(key, item))
            {
                throw new OrderValidationException(
                    $"В заказе обнаружены повторяющиеся позиции: «{item.ProductName}», размер {item.SizeText}. Объедините их в одну строку.");
            }
        }

        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            using (var checkCommand = new SqlCommand("SELECT COUNT(*) FROM dbo.Orders WHERE OrderId = @OrderId;", connection, transaction))
            {
                checkCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
                {
                    throw new OrderValidationException(
                        $"Заказ №{orderId} не найден. Возможно, он уже был удалён. Обновите список заказов.");
                }
            }

            var oldQuantities = new Dictionary<(int ProductId, int SizeId), int>();
            var oldKeys = new List<(int ProductId, int SizeId)>();
            using (var oldCommand = new SqlCommand(
                       "SELECT ProductId, SizeId, Quantity FROM dbo.OrderItems WHERE OrderId = @OrderId;",
                       connection, transaction))
            {
                oldCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                using var reader = oldCommand.ExecuteReader();
                while (reader.Read())
                {
                    var key = (reader.GetInt32(0), reader.GetInt32(1));
                    oldQuantities[key] = reader.GetInt32(2);
                    oldKeys.Add(key);
                }
            }

            var allKeys = new List<(int ProductId, int SizeId)>(oldKeys);
            foreach (var key in newByKey.Keys)
            {
                if (!oldQuantities.ContainsKey(key))
                {
                    allKeys.Add(key);
                }
            }

            foreach (var key in allKeys)
            {
                var oldQuantity = oldQuantities.GetValueOrDefault(key);
                var newQuantity = newByKey.TryGetValue(key, out var item) ? item.Quantity : 0;
                if (oldQuantity == newQuantity)
                {
                    continue;
                }

                var currentStock = GetStockForUpdate(connection, transaction, key.ProductId, key.SizeId);
                if (currentStock < 0)
                {
                    if (newQuantity > 0 && item != null)
                    {
                        throw new OrderValidationException(
                            BuildInsufficientStockMessage(item, Math.Max(oldQuantity, 0), newQuantity));
                    }

                    continue;
                }

                var resultingStock = currentStock + oldQuantity - newQuantity;
                if (resultingStock < 0)
                {
                    throw new OrderValidationException(
                        BuildInsufficientStockMessage(item!, currentStock + oldQuantity, newQuantity));
                }

                UpdateStock(connection, transaction, key.ProductId, key.SizeId, resultingStock);
            }

            using (var dateCommand = new SqlCommand("UPDATE dbo.Orders SET OrderDate = @OrderDate WHERE OrderId = @OrderId;", connection, transaction))
            {
                dateCommand.Parameters.Add("@OrderDate", SqlDbType.DateTime2).Value = newOrderDate.Date;
                dateCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                dateCommand.ExecuteNonQuery();
            }

            using (var deleteCommand = new SqlCommand("DELETE FROM dbo.OrderItems WHERE OrderId = @OrderId;", connection, transaction))
            {
                deleteCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                deleteCommand.ExecuteNonQuery();
            }

            foreach (var item in newItems)
            {
                InsertOrderItem(connection, transaction, orderId, item);
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void DeleteOrder(int orderId)
    {
        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            using (var checkCommand = new SqlCommand("SELECT COUNT(*) FROM dbo.Orders WHERE OrderId = @OrderId;", connection, transaction))
            {
                checkCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
                {
                    throw new OrderValidationException(
                        $"Заказ №{orderId} не найден. Возможно, он уже был удалён. Обновите список заказов.");
                }
            }

            var items = new List<(int ProductId, int SizeId, int Quantity)>();
            using (var itemsCommand = new SqlCommand(
                       "SELECT ProductId, SizeId, Quantity FROM dbo.OrderItems WHERE OrderId = @OrderId;",
                       connection, transaction))
            {
                itemsCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                using var reader = itemsCommand.ExecuteReader();
                while (reader.Read())
                {
                    items.Add((reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2)));
                }
            }

            foreach (var item in items)
            {
                using var restoreCommand = new SqlCommand("""
                    UPDATE dbo.StockItems
                    SET Quantity = Quantity + @Quantity
                    WHERE ProductId = @ProductId AND SizeId = @SizeId;
                    IF @@ROWCOUNT = 0
                    BEGIN
                        INSERT INTO dbo.StockItems (ProductId, SizeId, Quantity)
                        VALUES (@ProductId, @SizeId, @Quantity);
                    END
                    """, connection, transaction);
                restoreCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                restoreCommand.Parameters.Add("@SizeId", SqlDbType.Int).Value = item.SizeId;
                restoreCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                restoreCommand.ExecuteNonQuery();
            }

            using (var deleteCommand = new SqlCommand("DELETE FROM dbo.Orders WHERE OrderId = @OrderId;", connection, transaction))
            {
                deleteCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                deleteCommand.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static void ValidateItems(IReadOnlyCollection<CartItem> items)
    {
        foreach (var item in items)
        {
            if (item.Quantity <= 0)
            {
                throw new OrderValidationException(
                    $"Для товара «{item.ProductName}» размера {item.SizeText} указано некорректное количество ({item.Quantity}). " +
                    "Количество должно быть целым положительным числом. Исправьте количество и повторите попытку.");
            }

            if (item.UnitPrice < 0)
            {
                throw new OrderValidationException(
                    $"Для товара «{item.ProductName}» размера {item.SizeText} указана некорректная цена. Обновите каталог и повторите оформление заказа.");
            }
        }
    }

    private static int GetStockForUpdate(SqlConnection connection, SqlTransaction transaction, int productId, int sizeId)
    {
        using var command = new SqlCommand("""
            SELECT Quantity
            FROM dbo.StockItems WITH (UPDLOCK, HOLDLOCK)
            WHERE ProductId = @ProductId AND SizeId = @SizeId;
            """, connection, transaction);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
        command.Parameters.Add("@SizeId", SqlDbType.Int).Value = sizeId;
        var result = command.ExecuteScalar();
        return result == null || result == DBNull.Value ? -1 : Convert.ToInt32(result);
    }

    private static void UpdateStock(SqlConnection connection, SqlTransaction transaction, int productId, int sizeId, int quantity)
    {
        using var command = new SqlCommand(
            "UPDATE dbo.StockItems SET Quantity = @Quantity WHERE ProductId = @ProductId AND SizeId = @SizeId;",
            connection, transaction);
        command.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
        command.Parameters.Add("@SizeId", SqlDbType.Int).Value = sizeId;
        command.ExecuteNonQuery();
    }

    private static void InsertOrderItem(SqlConnection connection, SqlTransaction transaction, int orderId, CartItem item)
    {
        using var command = new SqlCommand("""
            INSERT INTO dbo.OrderItems (OrderId, ProductId, SizeId, Quantity, UnitPrice)
            VALUES (@OrderId, @ProductId, @SizeId, @Quantity, @UnitPrice);
            """, connection, transaction);
        command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
        command.Parameters.Add("@SizeId", SqlDbType.Int).Value = item.SizeId;
        command.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
        command.Parameters.Add("@UnitPrice", SqlDbType.Decimal).Value = item.UnitPrice;
        command.Parameters["@UnitPrice"].Precision = 12;
        command.Parameters["@UnitPrice"].Scale = 2;
        command.ExecuteNonQuery();
    }

    private static string BuildInsufficientStockMessage(CartItem item, int available, int requested) =>
        $"Недостаточно товара «{item.ProductName}» (производитель: {item.Manufacturer}) размера {item.SizeText} на складе. " +
        $"Доступно для заказа: {available} шт., в заказе указано: {requested} шт. " +
        "Уменьшите количество или удалите товарную позицию из заказа и повторите попытку.";
}
