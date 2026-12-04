using PiRadar.Core.Domain;

namespace PiRadar.Core.Tests;

public class CurrencyDisplayNameTests
{
    [Fact]
    public void Every_currency_has_a_name_in_both_languages()
    {
        foreach (var currency in Enum.GetValues<Currency>())
        {
            using (AppLocale.Use(AppLanguage.Spanish))
            {
                Assert.False(string.IsNullOrWhiteSpace(currency.DisplayName()));
            }

            using (AppLocale.Use(AppLanguage.English))
            {
                Assert.False(string.IsNullOrWhiteSpace(currency.DisplayName()));
            }
        }
    }

    [Fact]
    public void Names_follow_the_language()
    {
        using (AppLocale.Use(AppLanguage.Spanish))
        {
            Assert.Equal("Libra esterlina", Currency.GBP.DisplayName());
        }

        using (AppLocale.Use(AppLanguage.English))
        {
            Assert.Equal("Pound sterling", Currency.GBP.DisplayName());
        }
    }
}
