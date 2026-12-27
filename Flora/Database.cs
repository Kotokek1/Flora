
using Microsoft.Data.Sqlite;
using System.Globalization;

namespace Flora;

public class Database
{
    private readonly string connectionString;

    public Database()
    {
        string databasePath = System.IO.Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "flora.db");

        connectionString = $"Data Source={databasePath};Foreign Keys=True";

        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = GetConnection();
        connection.Open();

        string sql = @"
            CREATE TABLE IF NOT EXISTS Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Price REAL NOT NULL,
                Quantity INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Sales (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SaleDate TEXT NOT NULL,
                TotalAmount REAL NOT NULL,
                PaymentStatus TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SaleItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SaleId INTEGER NOT NULL,
                ProductId INTEGER,
                ProductName TEXT NOT NULL,
                Quantity INTEGER NOT NULL,
                UnitPrice REAL NOT NULL,
                TotalPrice REAL NOT NULL,
                FOREIGN KEY (SaleId) REFERENCES Sales(Id)
            );

            CREATE TABLE IF NOT EXISTS Deliveries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SaleId INTEGER NOT NULL,
                Address TEXT NOT NULL,
                DeliveryDate TEXT NOT NULL,
                Status TEXT NOT NULL,
                FOREIGN KEY (SaleId) REFERENCES Sales(Id)
            );";

        using var command = new SqliteCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    public SqliteConnection GetConnection()
    {
        return new SqliteConnection(connectionString);
    }

    // КАТАЛОГ ТОВАРОВ

    public List<Product> GetProducts()
    {
        var products = new List<Product>();

        using var connection = GetConnection();
        connection.Open();

        string sql = "SELECT Id, Name, Price, Quantity FROM Products";

        using var command = new SqliteCommand(sql, connection);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            products.Add(new Product(
                reader.GetInt32(0),
                reader.GetString(1),
                Convert.ToDecimal(reader.GetDouble(2)),
                reader.GetInt32(3)));
        }

        return products;
    }

    public void AddProduct(Product product)
    {
        using var connection = GetConnection();
        connection.Open();

        string sql = @"
            INSERT INTO Products (Name, Price, Quantity)
            VALUES (@name, @price, @quantity);";

        using var command = new SqliteCommand(sql, connection);

        command.Parameters.AddWithValue("@name", product.Name);
        command.Parameters.AddWithValue("@price", product.Price);
        command.Parameters.AddWithValue("@quantity", product.Quantity);

        command.ExecuteNonQuery();
    }

    public void UpdateProduct(Product product)
    {
        using var connection = GetConnection();
        connection.Open();

        string sql = @"
            UPDATE Products
            SET Name = @name,
                Price = @price,
                Quantity = @quantity
            WHERE Id = @id;";

        using var command = new SqliteCommand(sql, connection);

        command.Parameters.AddWithValue("@id", product.Id);
        command.Parameters.AddWithValue("@name", product.Name);
        command.Parameters.AddWithValue("@price", product.Price);
        command.Parameters.AddWithValue("@quantity", product.Quantity);

        command.ExecuteNonQuery();
    }

    public void DeleteProduct(int id)
    {
        using var connection = GetConnection();
        connection.Open();

        string sql = "DELETE FROM Products WHERE Id = @id";

        using var command = new SqliteCommand(sql, connection);
        command.Parameters.AddWithValue("@id", id);

        command.ExecuteNonQuery();
    }

    // ОФОРМЛЕНИЕ ПРОДАЖИ

    public int CompleteSale(Sale sale)
    {
        if (sale.Items == null || sale.Items.Count == 0)
        {
            throw new InvalidOperationException(
                "Добавьте хотя бы один товар в продажу.");
        }

        var quantities = new Dictionary<int, int>();

        foreach (SaleItem item in sale.Items)
        {
            if (item.ProductId <= 0 || item.Quantity <= 0)
            {
                throw new InvalidOperationException(
                    "Проверьте товары и их количество.");
            }

            if (quantities.ContainsKey(item.ProductId))
            {
                quantities[item.ProductId] = checked(
                    quantities[item.ProductId] + item.Quantity);
            }
            else
            {
                quantities.Add(item.ProductId, item.Quantity);
            }
        }

        using var connection = GetConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        try
        {
            var saleItems = new List<SaleItem>();
            decimal totalAmount = 0;

            foreach (var entry in quantities)
            {
                int productId = entry.Key;
                int quantity = entry.Value;

                string productSql = @"
                    SELECT Name, Price, Quantity
                    FROM Products
                    WHERE Id = @id;";

                using var productCommand =
                    new SqliteCommand(productSql, connection, transaction);

                productCommand.Parameters.AddWithValue("@id", productId);

                using var reader = productCommand.ExecuteReader();

                if (!reader.Read())
                {
                    throw new InvalidOperationException(
                        "Один из выбранных товаров больше не существует.");
                }

                string productName = reader.GetString(0);
                decimal unitPrice = Convert.ToDecimal(reader.GetDouble(1));
                int availableQuantity = reader.GetInt32(2);

                reader.Close();

                if (availableQuantity < quantity)
                {
                    throw new InvalidOperationException(
                        $"Недостаточно товара «{productName}». " +
                        $"В наличии: {availableQuantity}, " +
                        $"запрошено: {quantity}.");
                }

                decimal itemTotal = unitPrice * quantity;

                saleItems.Add(new SaleItem
                {
                    ProductId = productId,
                    ProductName = productName,
                    Quantity = quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = itemTotal
                });

                totalAmount += itemTotal;
            }

            string saleSql = @"
                INSERT INTO Sales (SaleDate, TotalAmount, PaymentStatus)
                VALUES (@date, @total, @status);

                SELECT last_insert_rowid();";

            using var saleCommand =
                new SqliteCommand(saleSql, connection, transaction);

            DateTime saleDate = DateTime.Now;

            saleCommand.Parameters.AddWithValue(
                "@date",
                saleDate.ToString("O", CultureInfo.InvariantCulture));

            saleCommand.Parameters.AddWithValue("@total", totalAmount);
            saleCommand.Parameters.AddWithValue(
                "@status",
                "Оплачено успешно");

            int saleId = Convert.ToInt32(saleCommand.ExecuteScalar());

            foreach (SaleItem item in saleItems)
            {
                string itemSql = @"
                    INSERT INTO SaleItems
                    (SaleId, ProductId, ProductName, Quantity,
                     UnitPrice, TotalPrice)
                    VALUES
                    (@saleId, @productId, @name, @quantity,
                     @price, @total);";

                using var itemCommand =
                    new SqliteCommand(itemSql, connection, transaction);

                itemCommand.Parameters.AddWithValue("@saleId", saleId);
                itemCommand.Parameters.AddWithValue(
                    "@productId", item.ProductId);
                itemCommand.Parameters.AddWithValue(
                    "@name", item.ProductName);
                itemCommand.Parameters.AddWithValue(
                    "@quantity", item.Quantity);
                itemCommand.Parameters.AddWithValue(
                    "@price", item.UnitPrice);
                itemCommand.Parameters.AddWithValue(
                    "@total", item.TotalPrice);

                itemCommand.ExecuteNonQuery();

                string updateSql = @"
                    UPDATE Products
                    SET Quantity = Quantity - @quantity
                    WHERE Id = @id AND Quantity >= @quantity;";

                using var updateCommand =
                    new SqliteCommand(updateSql, connection, transaction);

                updateCommand.Parameters.AddWithValue(
                    "@quantity", item.Quantity);
                updateCommand.Parameters.AddWithValue(
                    "@id", item.ProductId);

                if (updateCommand.ExecuteNonQuery() != 1)
                {
                    throw new InvalidOperationException(
                        $"Не удалось списать товар «{item.ProductName}».");
                }
            }

            transaction.Commit();

            sale.Id = saleId;
            sale.SaleDate = saleDate;
            sale.TotalAmount = totalAmount;
            sale.PaymentStatus = "Оплачено успешно";
            sale.Items = saleItems;

            return saleId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    // ИСТОРИЯ ПРОДАЖ

    public List<Sale> GetSales()
    {
        var sales = new List<Sale>();

        using var connection = GetConnection();
        connection.Open();

        string sql = @"
            SELECT Id, SaleDate, TotalAmount, PaymentStatus
            FROM Sales
            ORDER BY Id DESC;";

        using var command = new SqliteCommand(sql, connection);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            sales.Add(new Sale
            {
                Id = reader.GetInt32(0),
                SaleDate = DateTime.Parse(
                    reader.GetString(1),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind),
                TotalAmount = Convert.ToDecimal(reader.GetDouble(2)),
                PaymentStatus = reader.GetString(3)
            });
        }

        return sales;
    }

    // ПОДРОБНЫЙ ЧЕК

    public Sale? GetSale(int saleId)
    {
        using var connection = GetConnection();
        connection.Open();

        string saleSql = @"
            SELECT Id, SaleDate, TotalAmount, PaymentStatus
            FROM Sales
            WHERE Id = @id;";

        using var saleCommand = new SqliteCommand(saleSql, connection);
        saleCommand.Parameters.AddWithValue("@id", saleId);

        using var reader = saleCommand.ExecuteReader();

        if (!reader.Read())
        {
            return null;
        }

        var sale = new Sale
        {
            Id = reader.GetInt32(0),
            SaleDate = DateTime.Parse(
                reader.GetString(1),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind),
            TotalAmount = Convert.ToDecimal(reader.GetDouble(2)),
            PaymentStatus = reader.GetString(3)
        };

        reader.Close();

        string itemsSql = @"
            SELECT Id, SaleId, ProductId, ProductName,
                   Quantity, UnitPrice, TotalPrice
            FROM SaleItems
            WHERE SaleId = @saleId
            ORDER BY Id;";

        using var itemsCommand = new SqliteCommand(
            itemsSql, connection);

        itemsCommand.Parameters.AddWithValue("@saleId", saleId);

        using var itemsReader = itemsCommand.ExecuteReader();

        while (itemsReader.Read())
        {
            sale.Items.Add(new SaleItem
            {
                Id = itemsReader.GetInt32(0),
                SaleId = itemsReader.GetInt32(1),
                ProductId = itemsReader.GetInt32(2),
                ProductName = itemsReader.GetString(3),
                Quantity = itemsReader.GetInt32(4),
                UnitPrice = Convert.ToDecimal(itemsReader.GetDouble(5)),
                TotalPrice = Convert.ToDecimal(itemsReader.GetDouble(6))
            });
        }

        return sale;
    }

    // ДОСТАВКА

    public void AddDelivery(Delivery delivery)
    {
        using var connection = GetConnection();
        connection.Open();

        string sql = @"
            INSERT INTO Deliveries
                (SaleId, Address, DeliveryDate, Status)
            VALUES
                (@saleId, @address, @date, @status);";

        using var command = new SqliteCommand(sql, connection);

        command.Parameters.AddWithValue("@saleId", delivery.SaleId);
        command.Parameters.AddWithValue("@address", delivery.Address);
        command.Parameters.AddWithValue(
            "@date",
            delivery.DeliveryDate.ToString(
                "O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue(
            "@status", "Ожидает доставки");

        command.ExecuteNonQuery();
    }

    public List<Delivery> GetDeliveries()
    {
        var deliveries = new List<Delivery>();

        using var connection = GetConnection();
        connection.Open();

        string sql = @"
            SELECT Id, SaleId, Address, DeliveryDate, Status
            FROM Deliveries
            ORDER BY Id DESC;";

        using var command = new SqliteCommand(sql, connection);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            deliveries.Add(new Delivery
            {
                Id = reader.GetInt32(0),
                SaleId = reader.GetInt32(1),
                Address = reader.GetString(2),
                DeliveryDate = DateTime.Parse(
                    reader.GetString(3),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind),
                Status = reader.GetString(4)
            });
        }

        return deliveries;
    }
}
