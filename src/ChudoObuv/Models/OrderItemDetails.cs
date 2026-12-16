using ChudoObuv.Services;

namespace ChudoObuv.Models;

public class OrderItemDetails
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public int SizeId { get; set; }
    public decimal SizeValue { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public string SizeText => PriceCalculator.FormatSize(SizeValue);
    public string UnitPriceDisplay => PriceCalculator.FormatMoney(UnitPrice);
    public decimal LineTotal => Quantity * UnitPrice;
    public string LineTotalDisplay => PriceCalculator.FormatMoney(LineTotal);
}
