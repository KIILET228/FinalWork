using System.Windows.Media;
using ChudoObuv.Services;

namespace ChudoObuv.Models;

public class Product
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Composition { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string ImageFileName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int SubcategoryId { get; set; }
    public string SubcategoryName { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public bool HasOrdersInPreviousMonth { get; set; }

    public decimal PriceWithDiscount => PriceCalculator.CalculatePrice(Price, HasOrdersInPreviousMonth);
    public string PriceDisplay => PriceCalculator.FormatMoney(PriceWithDiscount);
    public string BasePriceDisplay => PriceCalculator.FormatMoney(Price);
    public string DiscountLabel => HasOrdersInPreviousMonth ? string.Empty : "Скидка 25%";
    public string ManufacturerAndName => $"{Manufacturer} | {Name}";
    public string CategoryLine => $"Категория: {CategoryName}";
    public string StockLabel => TotalQuantity > 5 ? "много" : "мало";
    public string StockLine => $"Количество: {StockLabel}";
    public string CompositionLine => $"Состав: {Composition}";
    public bool IsLowStock => TotalQuantity <= 3;
    public ImageSource? ImageSource => ImageLoader.LoadProductImage(ImageFileName);
}
