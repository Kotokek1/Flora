
namespace Flora;

public class Delivery
{
    public int Id { get; set; }

    public int SaleId { get; set; }

    public string Address { get; set; } = "";

    public DateTime DeliveryDate { get; set; }

    public string Status { get; set; } = "Ожидает доставки";
}
