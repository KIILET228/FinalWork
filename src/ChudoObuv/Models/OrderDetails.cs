using ChudoObuv.Services;

namespace ChudoObuv.Models;

public class OrderDetails
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public int CustomerId { get; set; }
    public string CustomerFullName { get; set; } = string.Empty;
    public List<OrderItemDetails> Items { get; set; } = new();

    public string OrderDateDisplay => OrderDate.ToString("dd.MM.yyyy");
    public decimal TotalSum => Items.Sum(item => item.LineTotal);
    public string TotalSumDisplay => PriceCalculator.FormatMoney(TotalSum);
    public int TotalQuantity => Items.Sum(item => item.Quantity);
}
