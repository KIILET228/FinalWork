using ChudoObuv.Services;

namespace ChudoObuv.Models;

public class OrderSummary
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public int CustomerId { get; set; }
    public string CustomerFullName { get; set; } = string.Empty;
    public int PositionsCount { get; set; }
    public int TotalQuantity { get; set; }
    public decimal TotalSum { get; set; }

    public string OrderDateDisplay => OrderDate.ToString("dd.MM.yyyy");
    public string TotalSumDisplay => PriceCalculator.FormatMoney(TotalSum);
}
