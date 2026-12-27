
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace Flora;

public partial class SalesWindow : Window
{
    private readonly Database database = new();

    private readonly ObservableCollection<Product> products = new();

    private readonly ObservableCollection<SaleItem> cart = new();

    public SalesWindow()
    {
        InitializeComponent();

        CartGrid.ItemsSource = cart;

        LoadProducts();
        LoadSales();
        UpdateTotal();
    }

    private void LoadProducts()
    {
        products.Clear();

        foreach (Product product in database.GetProducts())
        {
            products.Add(product);
        }

        ProductComboBox.ItemsSource = products;

        if (products.Count > 0)
        {
            ProductComboBox.SelectedIndex = 0;
        }
    }

    private void LoadSales()
    {
        SalesGrid.ItemsSource = database.GetSales();
    }

    private void ProductComboBox_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (ProductComboBox.SelectedItem is Product product)
        {
            ProductPriceText.Text = $"{product.Price:N2} ₽";
        }
    }

    private void QuantityBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        // Количество проверяется при добавлении товара.
    }

    private void AddToSaleButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (ProductComboBox.SelectedItem is not Product product)
        {
            MessageBox.Show("Выберите товар.");
            return;
        }

        if (!int.TryParse(QuantityBox.Text, out int quantity) ||
            quantity <= 0)
        {
            MessageBox.Show("Введите корректное количество.");
            return;
        }

        if (quantity > product.Quantity)
        {
            MessageBox.Show(
                $"Недостаточно товара «{product.Name}». " +
                $"В наличии: {product.Quantity} шт.");

            return;
        }

        SaleItem? existingItem = cart.FirstOrDefault(
            item => item.ProductId == product.Id);

        int alreadyAdded = existingItem?.Quantity ?? 0;

        if (alreadyAdded + quantity > product.Quantity)
        {
            MessageBox.Show(
                $"Недостаточно товара «{product.Name}\". " +
                $"В наличии: {product.Quantity} шт.");

            return;
        }

        if (existingItem != null)
        {
            existingItem.Quantity += quantity;

            existingItem.TotalPrice =
                existingItem.UnitPrice * existingItem.Quantity;

            CartGrid.Items.Refresh();
        }
        else
        {
            cart.Add(new SaleItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = quantity,
                UnitPrice = product.Price,
                TotalPrice = product.Price * quantity
            });
        }

        QuantityBox.Text = "1";

        UpdateTotal();
    }

    private void RemoveCartItemButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (CartGrid.SelectedItem is not SaleItem selected)
        {
            MessageBox.Show("Выберите позицию для удаления.");
            return;
        }

        cart.Remove(selected);

        UpdateTotal();
    }

    private void UpdateTotal()
    {
        decimal total = cart.Sum(item => item.TotalPrice);

        int count = cart.Sum(item => item.Quantity);

        TotalAmountText.Text = $"{total:N2} ₽";

        CartCountText.Text = count.ToString();
    }

    private void CompleteSaleButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (cart.Count == 0)
        {
            MessageBox.Show("Добавьте товары в продажу.");
            return;
        }

        decimal total = cart.Sum(item => item.TotalPrice);

        MessageBoxResult result = MessageBox.Show(
            $"Подтвердить оплату на сумму {total:N2} ₽?",
            "Подтверждение продажи",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            Sale sale = new()
            {
                Items = cart.Select(item => new SaleItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice
                }).ToList()
            };

            int saleId = database.CompleteSale(sale);

            MessageBox.Show(
                $"Оплачено успешно.\n\n" +
                $"Чек №{saleId:D4}\n" +
                $"Сумма: {sale.TotalAmount:N2} ₽",
                "Продажа завершена",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            cart.Clear();

            LoadProducts();
            LoadSales();
            UpdateTotal();

            SalesTabs.SelectedIndex = 1;

            ShowReceipt(saleId);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Не удалось оформить продажу",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            LoadProducts();
        }
    }

    private void SalesTabs_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (e.Source != SalesTabs)
        {
            return;
        }

        bool historySelected = SalesTabs.SelectedIndex == 1;

        NewSalePanel.Visibility = historySelected
            ? Visibility.Collapsed
            : Visibility.Visible;

        HistoryPanel.Visibility = historySelected
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (historySelected)
        {
            LoadSales();
        }
    }

    private void SalesGrid_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (SalesGrid.SelectedItem is Sale sale)
        {
            ShowReceipt(sale.Id);
        }
    }

    private void ShowReceipt(int saleId)
    {
        Sale? sale = database.GetSale(saleId);

        if (sale == null)
        {
            return;
        }

        ReceiptNumberText.Text = $"Чек №{sale.Id:D4}";

        ReceiptDateText.Text =
            sale.SaleDate.ToString("dd.MM.yyyy HH:mm");

        ReceiptGrid.ItemsSource = sale.Items;

        ReceiptStatusText.Text = sale.PaymentStatus;

        ReceiptTotalText.Text = $"{sale.TotalAmount:N2} ₽";
    }
}
