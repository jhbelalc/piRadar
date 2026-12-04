using PiRadar.Core.Analytics;
using PiRadar.Core.Domain;

namespace PiRadar.Core.Tests;

public class RegionDateTests
{
    private static readonly DateTime Today = new(2026, 9, 25);

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("US", true)]
    [InlineData("pr", true)]
    [InlineData("GB", false)]
    [InlineData("AU", false)]
    public void UsesUsDates_in_english(string? region, bool expected)
    {
        using var _ = AppLocale.Use(AppLanguage.English);
        using var __ = AppLocale.UseRegion(region);
        Assert.Equal(expected, AppLocale.UsesUsDates);
    }

    [Fact]
    public void Spanish_never_uses_us_dates_and_keeps_monday()
    {
        using var _ = AppLocale.Use(AppLanguage.Spanish);
        using var __ = AppLocale.UseRegion("US");
        Assert.False(AppLocale.UsesUsDates);
        Assert.Equal(DayOfWeek.Monday, AppLocale.FirstDayOfWeek);
        Assert.Equal("es-CO", AppLocale.Culture.Name);
    }

    [Fact]
    public void Us_english_keeps_sunday_start_and_month_first_labels()
    {
        using var _ = AppLocale.Use(AppLanguage.English);
        using var __ = AppLocale.UseRegion("US");
        Assert.Equal(DayOfWeek.Sunday, AppLocale.FirstDayOfWeek);
        Assert.Equal("en-US", AppLocale.Culture.Name);
        Assert.Equal("Thursday, Sep 24", DateLabels.Day(new DateTime(2026, 9, 24), new DateTime(2026, 9, 28)));
        Assert.Equal("Monday, Dec 29, 2025", DateLabels.Day(new DateTime(2025, 12, 29), new DateTime(2026, 9, 28)));
        Assert.Equal("Sep 25, 2026", DateLabels.Short(Today));
    }

    [Theory]
    [InlineData("GB")]
    [InlineData("AU")]
    public void Other_english_regions_are_day_first_and_start_on_monday(string region)
    {
        using var _ = AppLocale.Use(AppLanguage.English);
        using var __ = AppLocale.UseRegion(region);
        Assert.Equal(DayOfWeek.Monday, AppLocale.FirstDayOfWeek);
        Assert.Equal("en-GB", AppLocale.Culture.Name);
        Assert.Equal("Thursday, 24 Sep", DateLabels.Day(new DateTime(2026, 9, 24), new DateTime(2026, 9, 28)));
        Assert.Equal("Monday, 29 Dec 2025", DateLabels.Day(new DateTime(2025, 12, 29), new DateTime(2026, 9, 28)));
        Assert.Equal("25 Sep 2026", DateLabels.Short(Today));
        Assert.Equal("6:42 PM", DateLabels.Time(new DateTime(2026, 9, 25, 18, 42, 0)));
        Assert.Equal("Friday, 25 Sep 2026", Period.Containing(Today, PeriodGranularity.Day).Label);
        Assert.Equal("21 – 27 Sep 2026", Period.Containing(new DateTime(2026, 9, 21), PeriodGranularity.Week).Label);
        Assert.Equal("28 Sep – 4 Oct 2026", Period.Containing(new DateTime(2026, 9, 28), PeriodGranularity.Week).Label);
    }

    [Fact]
    public void Numbers_are_the_same_in_gb_and_us()
    {
        using var _ = AppLocale.Use(AppLanguage.English);
        string us, gb;
        using (AppLocale.UseRegion("US")) us = new Money(123456, Currency.USD).ToString();
        using (AppLocale.UseRegion("GB")) gb = new Money(123456, Currency.USD).ToString();
        Assert.Equal("$1,234.56", us);
        Assert.Equal(us, gb);
    }

    [Fact]
    public void Week_starts_on_monday_in_gb_english()
    {
        using var _ = AppLocale.Use(AppLanguage.English);
        using var __ = AppLocale.UseRegion("GB");
        Assert.Equal(new DateTime(2026, 9, 21), Period.Containing(new DateTime(2026, 9, 25), PeriodGranularity.Week).Start);
    }

    [Theory]
    [InlineData(AppLanguage.English, "US", "MM/dd/yyyy")]
    [InlineData(AppLanguage.English, null, "MM/dd/yyyy")]
    [InlineData(AppLanguage.English, "GB", "dd/MM/yyyy")]
    [InlineData(AppLanguage.English, "AU", "dd/MM/yyyy")]
    [InlineData(AppLanguage.Spanish, "US", "dd/MM/yyyy")]
    public void Input_date_format_follows_language_and_region(AppLanguage language, string? region, string expected)
    {
        using var _ = AppLocale.Use(language);
        using var __ = AppLocale.UseRegion(region);
        Assert.Equal(expected, AppLocale.InputDateFormat);
    }
}
