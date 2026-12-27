
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace Flora;

public partial class StockWindow : Window
{
    private readonly Database database = new();
    private readonly ObservableCollection<Product> products = new();

    public StockWindow()
    {
        InitializeComponent();

        StockGrid.ItemsSource = products;

        LoadStock();
    }

    private void LoadStock()
    {
        products.Clear();

        List<Product> databaseProducts = database.GetProducts();

        foreach (Product product in databaseProducts)
        {
            products.Add(product);
        }

        UpdateStatistics();
        FilterProducts();
    }

    private void UpdateStatistics()
    {
        ProductsCountText.Text = products.Count.ToString();

        int totalQuantity = products.Sum(product => product.Quantity);
        TotalQuantityText.Text = totalQuantity.ToString();

        int lowStock = products.Count(product => product.Quantity <= 10);
        LowStockText.Text = lowStock.ToString();

        StockStatusText.Text = lowStock > 0
            ? $"Товаров с низким остатком: {lowStock}"
            : "Все товары имеют достаточный остаток";
    }

    private void SearchBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        FilterProducts();
    }

    private void FilterProducts()
    {
        string search = SearchBox.Text.Trim();

        var filteredProducts = products
            .Where(product =>
                product.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        StockGrid.ItemsSource = filteredProducts;
    }
}
