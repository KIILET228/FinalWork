using ChudoObuv.Services;

namespace ChudoObuv.Models;

public class SizeStockItem
{
    public int SizeId { get; set; }
    public decimal SizeValue { get; set; }
    public int Quantity { get; set; }

    public string SizeText => PriceCalculator.FormatSize(SizeValue);
    public bool IsAvailable => Quantity > 0;
    public string DisplayName => IsAvailable
        ? $"{SizeText} (в наличии: {Quantity} шт.)"
        : $"{SizeText} (нет в наличии)";

    public override string ToString() => DisplayName;
}
