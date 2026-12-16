using ChudoObuv.Services;

namespace ChudoObuv.Models;

public class OrderDraft
{
    public int? OrderId { get; set; }
    public int CustomerId { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.Today;
    public List<CartItem> Items { get; } = new();
    public Dictionary<(int ProductId, int SizeId), int> OriginalQuantities { get; } = new();

    public decimal TotalSum => Items.Sum(item => item.LineTotal);
    public int TotalQuantity => Items.Sum(item => item.Quantity);
    public int PositionsCount => Items.Count;
    public string TotalDisplay => PriceCalculator.FormatMoney(TotalSum);

    public CartItem? Find(int productId, int sizeId) =>
        Items.FirstOrDefault(item => item.ProductId == productId && item.SizeId == sizeId);

    public int GetOriginalQuantity(int productId, int sizeId) =>
        OriginalQuantities.TryGetValue((productId, sizeId), out var quantity) ? quantity : 0;

    public int GetMaxAllowedQuantity(int productId, int sizeId, int currentStock) =>
        currentStock + GetOriginalQuantity(productId, sizeId);

    public void AddOrUpdate(int productId, string productName, string manufacturer,
        int sizeId, decimal sizeValue, int quantity, decimal unitPrice)
    {
        var existing = Find(productId, sizeId);
        if (existing != null)
        {
            existing.Quantity += quantity;
            existing.UnitPrice = unitPrice;
            return;
        }

        Items.Add(new CartItem
        {
            ProductId = productId,
            ProductName = productName,
            Manufacturer = manufacturer,
            SizeId = sizeId,
            SizeValue = sizeValue,
            Quantity = quantity,
            UnitPrice = unitPrice
        });
    }
}
