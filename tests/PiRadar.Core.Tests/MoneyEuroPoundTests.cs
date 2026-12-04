using PiRadar.Core.Domain;

namespace PiRadar.Core.Tests;

public class MoneyEuroPoundTests
{
    [Theory]
    [InlineData(1250, Currency.EUR, "12,50 €")]
    [InlineData(-123456, Currency.EUR, "-1.234,56 €")]
    [InlineData(1250, Currency.GBP, "12,50 £")]
    [InlineData(123456789, Currency.GBP, "1.234.567,89 £")]
    public void ToString_spanish_puts_the_symbol_after(long minor, Currency currency, string expected)
    {
        using var _ = AppLocale.Use(AppLanguage.Spanish);
        Assert.Equal(expected, new Money(minor, currency).ToString());
    }

    [Theory]
    [InlineData(1250, Currency.EUR, "€12.50")]
    [InlineData(-1250, Currency.EUR, "-€12.50")]
    [InlineData(123456, Currency.EUR, "€1,234.56")]
    [InlineData(1250, Currency.GBP, "£12.50")]
    [InlineData(-123456, Currency.GBP, "-£1,234.56")]
    public void ToString_english_puts_the_symbol_before(long minor, Currency currency, string expected)
    {
        using var _ = AppLocale.Use(AppLanguage.English);
        Assert.Equal(expected, new Money(minor, currency).ToString());
    }

    [Fact]
    public void SymbolAfter_only_for_euro_and_pound_in_spanish()
    {
        using (AppLocale.Use(AppLanguage.Spanish))
        {
            Assert.True(Currency.EUR.SymbolAfter());
            Assert.True(Currency.GBP.SymbolAfter());
            Assert.False(Currency.USD.SymbolAfter());
            Assert.False(Currency.COP.SymbolAfter());
        }

        using (AppLocale.Use(AppLanguage.English))
        {
            Assert.False(Currency.EUR.SymbolAfter());
        }
    }

    [Fact]
    public void ParseCode_and_scale()
    {
        Assert.Equal(Currency.EUR, CurrencyExtensions.ParseCode("EUR"));
        Assert.Equal(Currency.GBP, CurrencyExtensions.ParseCode("GBP"));
        Assert.Equal(2, Currency.EUR.Scale());
        Assert.Equal(2, Currency.GBP.Scale());
        Assert.Equal(new Money(1250, Currency.EUR), Money.FromDecimal(12.50m, Currency.EUR));
        Assert.Throws<ArgumentException>(() => Money.FromDecimal(12.505m, Currency.GBP));
    }

    [Theory]
    [InlineData("12,50 €", Currency.EUR, 1250)]
    [InlineData("€12.50", Currency.EUR, 1250)]
    [InlineData("1.234,56€", Currency.EUR, 123456)]
    [InlineData("EUR 12,50", Currency.EUR, 1250)]
    [InlineData("12,50 eur", Currency.EUR, 1250)]
    [InlineData("£4.20", Currency.GBP, 420)]
    [InlineData("4,20 GBP", Currency.GBP, 420)]
    [InlineData("GBP 1,234.56", Currency.GBP, 123456)]
    public void MoneyParser_accepts_euro_and_pound_symbols(string text, Currency currency, long expectedMinor)
    {
        Assert.True(MoneyParser.TryParse(text, currency, out var money, out var error), error);
        Assert.Equal(new Money(expectedMinor, currency), money);
    }

    [Theory]
    [InlineData("ES", Currency.EUR)]
    [InlineData("DE", Currency.EUR)]
    [InlineData("BG", Currency.EUR)]
    [InlineData("AD", Currency.EUR)]
    [InlineData("xk", Currency.EUR)]
    [InlineData("GB", Currency.GBP)]
    [InlineData("JE", Currency.GBP)]
    [InlineData("CO", Currency.COP)]
    [InlineData("MX", Currency.USD)]
    [InlineData("CA", Currency.USD)]
    [InlineData("US", Currency.USD)]
    [InlineData("JP", Currency.USD)]
    [InlineData(null, Currency.USD)]
    [InlineData("", Currency.USD)]
    public void RegionCurrency_maps_regions(string? region, Currency expected) =>
        Assert.Equal(expected, RegionCurrency.ForRegion(region));
}
