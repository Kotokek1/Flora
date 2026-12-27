
using System.Windows;

namespace Flora;

public partial class DeliveryWindow : Window
{
    private readonly Database database = new();

    public DeliveryWindow()
    {
        InitializeComponent();

        LoadSales();
        LoadDeliveries();
    }

    private void LoadSales()
    {
        var sales = database.GetSales();

        SaleComboBox.ItemsSource = sales
            .Select(sale => new SaleOption
            {
                SaleId = sale.Id,
                DisplayText = $"Чек №{sale.Id} — {sale.TotalAmount:N2} ₽"
            })
            .ToList();
    }

    private void LoadDeliveries()
    {
        DeliveriesGrid.ItemsSource = database.GetDeliveries();
    }

    private void CreateDeliveryButton_Click(object sender, RoutedEventArgs e)
    {
        if (SaleComboBox.SelectedItem is not SaleOption selectedSale)
        {
            MessageBox.Show(
                "Выберите чек.",
                "Доставка",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        string address = AddressTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(address))
        {
            MessageBox.Show(
                "Введите адрес доставки.",
                "Доставка",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        var delivery = new Delivery
        {
            SaleId = selectedSale.SaleId,
            Address = address,
            DeliveryDate = DateTime.Now,
            Status = "Ожидает доставки"
        };

        database.AddDelivery(delivery);

        AddressTextBox.Clear();

        LoadDeliveries();

        MessageBox.Show(
            "Доставка успешно оформлена.",
            "Доставка",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private class SaleOption
    {
        public int SaleId { get; set; }

        public string DisplayText { get; set; } = "";
    }
}
