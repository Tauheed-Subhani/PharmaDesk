using System.Globalization;

namespace PharmaDesk.Models;

// Shows prices the same way everywhere: "Rs. 45" or "Rs. 45.50"
public static class MoneyFormat
{
    public static string Rs(decimal amount)
    {
        var format = amount == Math.Floor(amount) ? "N0" : "N2";
        return "Rs. " + amount.ToString(format, CultureInfo.InvariantCulture);
    }
}
