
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

        connectionString = $"Data Source={databasePath}";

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
            );";

        using var command = new SqliteCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    public SqliteConnection GetConnection()
    {
        return new SqliteConnection(connectionString);
    }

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
}
