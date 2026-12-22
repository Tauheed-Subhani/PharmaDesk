using PharmaDesk.Models;

namespace PharmaDesk.Tests;

// How prices are written on the site
public class MoneyFormatTests
{
    [Fact]
    public void Rs_WholeAmount_HasNoDecimals()
    {
        Assert.Equal("Rs. 45", MoneyFormat.Rs(45m));
    }

    [Fact]
    public void Rs_AmountWithPaisa_HasTwoDecimals()
    {
        Assert.Equal("Rs. 45.50", MoneyFormat.Rs(45.5m));
    }

    [Fact]
    public void Rs_BigAmount_HasAComma()
    {
        Assert.Equal("Rs. 1,250", MoneyFormat.Rs(1250m));
    }
}
