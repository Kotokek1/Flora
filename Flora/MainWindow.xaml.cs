using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Flora;

public partial class MainWindow : Window
{
    private ObservableCollection<Product> products = new();

    public MainWindow()
    {
        InitializeComponent();

        products.Add(new Product("Красные розы", 250, 50));
        products.Add(new Product("Тюльпаны", 120, 100));
        products.Add(new Product("Хризантемы", 180, 35));

        ProductsGrid.ItemsSource = products;
        UpdateCount();
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ReadFields(out string name, out decimal price, out int quantity))
            return;

        products.Add(new Product(name, price, quantity));

        ClearFields();
        UpdateCount();
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not Product selected)
        {
            MessageBox.Show("Сначала выберите товар в таблице.");
            return;
        }

        if (!ReadFields(out string name, out decimal price, out int quantity))
            return;

        selected.Name = name;
        selected.Price = price;
        selected.Quantity = quantity;

        ProductsGrid.Items.Refresh();

        ClearFields();
        UpdateCount();
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not Product selected)
        {
            MessageBox.Show("Сначала выберите товар для удаления.");
            return;
        }

        MessageBoxResult result = MessageBox.Show(
            $"Удалить товар «{selected.Name}»?",
            "Удаление товара",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            products.Remove(selected);
            ClearFields();
            UpdateCount();
        }
    }

    private void ProductsGrid_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is Product selected)
        {
            NameBox.Text = selected.Name;
            PriceBox.Text = selected.Price.ToString(
                CultureInfo.InvariantCulture);
            QuantityBox.Text = selected.Quantity.ToString();
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        ClearFields();
    }

    private void ClearFields()
    {
        NameBox.Clear();
        PriceBox.Clear();
        QuantityBox.Clear();
        ProductsGrid.SelectedItem = null;
    }

    private bool ReadFields(
        out string name,
        out decimal price,
        out int quantity)
    {
        name = NameBox.Text.Trim();
        price = 0;
        quantity = 0;

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Введите название товара.");
            return false;
        }

        string priceText = PriceBox.Text.Trim().Replace(',', '.');

        if (!decimal.TryParse(
                priceText,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out price) || price < 0)
        {
            MessageBox.Show("Введите корректную цену.");
            return false;
        }

        if (!int.TryParse(QuantityBox.Text, out quantity) || quantity < 0)
        {
            MessageBox.Show("Введите корректное количество.");
            return false;
        }

        return true;
    }

    private void UpdateCount()
    {
        CountText.Text = $"Товаров: {products.Count}";
    }
}

public class Product
{
    public string Name { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }

    public Product(string name, decimal price, int quantity)
    {
        Name = name;
        Price = price;
        Quantity = quantity;
    }
}
