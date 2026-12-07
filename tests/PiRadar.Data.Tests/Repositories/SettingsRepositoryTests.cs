using PiRadar.Core.Domain;
using PiRadar.Data.Repositories;

namespace PiRadar.Data.Tests.Repositories;

public class SettingsRepositoryTests
{
    [Fact]
    public async Task BaseCurrency_DefaultsToSeed_AndCanChange()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        Assert.Equal(Currency.COP, await repo.GetBaseCurrencyAsync());
        await repo.SetBaseCurrencyAsync(Currency.USD);
        Assert.Equal(Currency.USD, await repo.GetBaseCurrencyAsync());
        Assert.Equal("USD", await repo.GetAsync(AppSettingKeys.BaseCurrency));
    }

    [Fact]
    public async Task BaseCurrency_InvalidStoredValue_FallsBackToCop()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        await repo.SetAsync(AppSettingKeys.BaseCurrency, "1");

        Assert.Equal(Currency.COP, await repo.GetBaseCurrencyAsync());
    }

    [Fact]
    public async Task LastBackupAt_IsNullUntilSet_ThenRoundTripsAsUtc()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);
        var when = new DateTime(2026, 9, 24, 3, 15, 30, 123, DateTimeKind.Utc);

        Assert.Null(await repo.GetLastBackupAtAsync());
        await repo.SetLastBackupAtAsync(when);

        var loaded = await repo.GetLastBackupAtAsync();
        Assert.Equal(when, loaded);
        Assert.Equal(DateTimeKind.Utc, loaded!.Value.Kind);
    }

    [Fact]
    public async Task LastBackupAt_ConvertsLocalToUtc()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);
        var local = new DateTime(2026, 9, 23, 22, 0, 0, DateTimeKind.Local);

        await repo.SetLastBackupAtAsync(local);

        Assert.Equal(local.ToUniversalTime(), await repo.GetLastBackupAtAsync());
    }

    [Fact]
    public async Task GetUnknownKey_ReturnsNull()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        Assert.Null(await repo.GetAsync("missing"));
    }

    [Fact]
    public async Task HomeTitle_DefaultsUntilChanged_AndResetsWhenEmpty()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        Assert.Equal(HomeTitle.Default, await repo.GetHomeTitleAsync());

        Assert.Equal("Mi Cartera", await repo.SetHomeTitleAsync("  Mi   Cartera "));
        Assert.Equal("Mi Cartera", await repo.GetHomeTitleAsync());

        Assert.Equal(HomeTitle.Default, await repo.SetHomeTitleAsync("   "));
        Assert.Equal(HomeTitle.Default, await repo.GetHomeTitleAsync());
        Assert.Null(await repo.GetAsync(AppSettingKeys.HomeTitle));
    }

    [Fact]
    public async Task HomeTitle_TooLongStoredValue_IsCutOnRead()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        // Un respaldo editado a mano o de una versión futura no debe romper el encabezado.
        await repo.SetAsync(AppSettingKeys.HomeTitle, new string('x', 80));

        Assert.Equal(HomeTitle.MaxLength, (await repo.GetHomeTitleAsync()).Length);
    }
}

public class SettingsCurrenciesTests
{
    [Fact]
    public async Task Default_is_cop_and_usd()
    {
        await using var temp = await TempHost.OpenAsync();

        Assert.Equal([Currency.COP, Currency.USD], await new SettingsRepository(temp.Host).GetCurrenciesInUseAsync());
    }

    [Fact]
    public async Task Includes_base_and_currencies_with_transactions_base_first()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);
        var category = (await new CategoryRepository(temp.Host).GetAllAsync()).First(c => c.Kind == TransactionType.Expense).Id;
        await new TransactionRepository(temp.Host, temp.Clock).AddAsync(TestData.Expense(category, 1000, currency: Currency.GBP));
        await repo.SetAsync(AppSettingKeys.Currencies, "COP");
        await repo.SetAsync(AppSettingKeys.BaseCurrency, "JPY");

        Assert.Equal([Currency.JPY, Currency.COP, Currency.GBP], await repo.GetCurrenciesInUseAsync());
    }

    [Fact]
    public async Task Currencies_with_transactions_lists_only_those_used()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);
        Assert.Empty(await repo.GetCurrenciesWithTransactionsAsync());

        var category = (await new CategoryRepository(temp.Host).GetAllAsync()).First(c => c.Kind == TransactionType.Expense).Id;
        await new TransactionRepository(temp.Host, temp.Clock).AddAsync(TestData.Expense(category, 1000, currency: Currency.GBP));

        Assert.Equal([Currency.GBP], await repo.GetCurrenciesWithTransactionsAsync());
    }

    [Fact]
    public async Task Unknown_codes_are_ignored()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);
        await repo.SetAsync(AppSettingKeys.Currencies, "EUR, XXX,1,,usd,COP");

        Assert.Equal([Currency.COP, Currency.EUR], await repo.GetCurrenciesInUseAsync());
    }

    [Fact]
    public async Task Set_rejects_empty_and_keeps_the_base()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        await Assert.ThrowsAsync<DomainValidationException>(() => repo.SetCurrenciesInUseAsync([]));
        await repo.SetCurrenciesInUseAsync([Currency.EUR]);

        Assert.Equal([Currency.COP, Currency.EUR], await repo.GetCurrenciesInUseAsync());
        Assert.Equal("EUR,COP", await repo.GetAsync(AppSettingKeys.Currencies));
    }

    [Fact]
    public async Task SetBase_adds_the_new_base_to_the_list()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        await repo.SetBaseCurrencyAsync(Currency.EUR);

        Assert.Equal("COP,USD,EUR", await repo.GetAsync(AppSettingKeys.Currencies));
        Assert.Equal([Currency.EUR, Currency.COP, Currency.USD], await repo.GetCurrenciesInUseAsync());
    }

    [Fact]
    public async Task ApplyInitialCurrency_sets_base_and_a_single_currency()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        await repo.ApplyInitialCurrencyAsync(Currency.EUR);

        Assert.Equal(Currency.EUR, await repo.GetBaseCurrencyAsync());
        Assert.Equal("EUR", await repo.GetAsync(AppSettingKeys.Currencies));
        Assert.Equal([Currency.EUR], await repo.GetCurrenciesInUseAsync());
    }

    [Fact]
    public async Task AppLock_DefaultsToOffAndOneMinute_ThenRoundTrips()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        Assert.Equal((false, TimeSpan.FromSeconds(60)), await repo.GetAppLockAsync());

        await repo.SetAppLockEnabledAsync(true);
        await repo.SetAppLockTimeoutAsync(TimeSpan.FromSeconds(300));
        Assert.Equal((true, TimeSpan.FromSeconds(300)), await repo.GetAppLockAsync());

        await repo.SetAppLockTimeoutAsync(TimeSpan.Zero);
        await repo.SetAppLockEnabledAsync(false);
        Assert.Equal((false, TimeSpan.Zero), await repo.GetAppLockAsync());
    }

    [Fact]
    public async Task AppLock_InvalidStoredOrRequestedValues_AreHandled()
    {
        await using var temp = await TempHost.OpenAsync();
        var repo = new SettingsRepository(temp.Host);

        await repo.SetAsync(AppSettingKeys.AppLockTimeout, "77");
        Assert.Equal(TimeSpan.FromSeconds(60), (await repo.GetAppLockAsync()).Timeout);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => repo.SetAppLockTimeoutAsync(TimeSpan.FromSeconds(77)));
    }
}
