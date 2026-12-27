
namespace Flora;

public class Sale
{
    public int Id { get; set; }

    public DateTime SaleDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string PaymentStatus { get; set; } = "Оплачено успешно";

    public List<SaleItem> Items { get; set; } = new();
}
