using System.Globalization;

namespace ChudoObuv.Services;

public static class PriceCalculator
{
    public const decimal DiscountRate = 0.25m;
    private static readonly CultureInfo RussianCulture = CultureInfo.GetCultureInfo("ru-RU");

    public static (DateTime Start, DateTime End) GetPreviousMonthRange(DateTime calculationDate)
    {
        var currentMonthStart = new DateTime(calculationDate.Year, calculationDate.Month, 1);
        return (currentMonthStart.AddMonths(-1), currentMonthStart);
    }

    public static decimal CalculatePrice(decimal basePrice, bool hasOrdersInPreviousMonth)
    {
        if (hasOrdersInPreviousMonth)
        {
            return basePrice;
        }

        var discounted = basePrice * (1m - DiscountRate);
        return Math.Round(discounted, 2, MidpointRounding.AwayFromZero);
    }

    public static string FormatMoney(decimal amount) =>
        $"{amount.ToString("N2", RussianCulture)} руб.";

    public static string FormatSize(decimal size) =>
        size.ToString("0.#", CultureInfo.InvariantCulture);
}
