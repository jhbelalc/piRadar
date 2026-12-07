using System.Globalization;
using PiRadar.Core.Abstractions;
using PiRadar.Core.Domain;
using PiRadar.Core.Security;
using PiRadar.Data.Records;

namespace PiRadar.Data.Repositories;

internal sealed class SettingsRepository(DatabaseHost host) : RepositoryBase(host), ISettingsRepository
{
    public async Task<string?> GetAsync(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return (await Connection.FindAsync<AppSettingRecord>(key))?.Value;
    }

    public async Task SetAsync(string key, string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(value);
        await Connection.InsertOrReplaceAsync(new AppSettingRecord { Key = key, Value = value });
    }

    public async Task<Currency> GetBaseCurrencyAsync()
    {
        var code = await GetAsync(AppSettingKeys.BaseCurrency);
        try
        {
            return code is null ? Currency.COP : CurrencyExtensions.ParseCode(code);
        }
        catch (FormatException)
        {
            return Currency.COP;
        }
    }

    public async Task SetBaseCurrencyAsync(Currency currency)
    {
        // Una sola transacción: la base nueva y la lista de monedas cambian juntas.
        await InTransactionAsync(db =>
        {
            var stored = ReadStoredCurrencies(db.Find<AppSettingRecord>(AppSettingKeys.Currencies)?.Value);
            db.InsertOrReplace(new AppSettingRecord { Key = AppSettingKeys.BaseCurrency, Value = currency.ToString() });
            if (!stored.Contains(currency))
            {
                db.InsertOrReplace(new AppSettingRecord
                {
                    Key = AppSettingKeys.Currencies,
                    Value = string.Join(',', stored.Append(currency).Select(c => c.ToString())),
                });
            }

            return 0;
        });
    }

    public async Task<IReadOnlyList<Currency>> GetCurrenciesInUseAsync()
    {
        var baseCurrency = await GetBaseCurrencyAsync();
        var set = (await ReadStoredCurrenciesAsync()).ToHashSet();
        set.Add(baseCurrency);
        foreach (var code in await Connection.QueryScalarsAsync<string>("""SELECT DISTINCT "Currency" FROM "Transactions" """))
        {
            if (TryParseCurrency(code, out var used))
            {
                set.Add(used);
            }
        }

        return [baseCurrency, .. set.Where(c => c != baseCurrency).OrderBy(c => (int)c)];
    }

    public async Task<IReadOnlyList<Currency>> GetCurrenciesWithTransactionsAsync()
    {
        var set = new HashSet<Currency>();
        foreach (var code in await Connection.QueryScalarsAsync<string>("""SELECT DISTINCT "Currency" FROM "Transactions" """))
        {
            if (TryParseCurrency(code, out var used))
            {
                set.Add(used);
            }
        }

        return [.. set.OrderBy(c => (int)c)];
    }

    public async Task SetCurrenciesInUseAsync(IEnumerable<Currency> currencies)
    {
        ArgumentNullException.ThrowIfNull(currencies);
        var list = currencies.Distinct().ToList();
        if (list.Count == 0)
        {
            throw new DomainValidationException(AppLocale.Pick("Elige al menos una moneda.", "Choose at least one currency."));
        }

        var baseCurrency = await GetBaseCurrencyAsync();
        if (!list.Contains(baseCurrency))
        {
            list.Add(baseCurrency);
        }

        await WriteCurrenciesAsync(list);
    }

    public async Task ApplyInitialCurrencyAsync(Currency currency)
    {
        await InTransactionAsync(db =>
        {
            db.InsertOrReplace(new AppSettingRecord { Key = AppSettingKeys.BaseCurrency, Value = currency.ToString() });
            db.InsertOrReplace(new AppSettingRecord { Key = AppSettingKeys.Currencies, Value = currency.ToString() });
            return 0;
        });
    }

    private async Task<List<Currency>> ReadStoredCurrenciesAsync() =>
        ReadStoredCurrencies(await GetAsync(AppSettingKeys.Currencies));

    private static List<Currency> ReadStoredCurrencies(string? value)
    {
        if (value is null)
        {
            return [Currency.COP, Currency.USD];
        }

        var list = new List<Currency>();
        foreach (var code in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (TryParseCurrency(code, out var currency) && !list.Contains(currency))
            {
                list.Add(currency);
            }
        }

        return list;
    }

    private Task WriteCurrenciesAsync(IEnumerable<Currency> currencies) =>
        SetAsync(AppSettingKeys.Currencies, string.Join(',', currencies.Select(c => c.ToString())));

    private static bool TryParseCurrency(string code, out Currency currency)
    {
        try
        {
            currency = CurrencyExtensions.ParseCode(code);
            return true;
        }
        catch (FormatException)
        {
            currency = default;
            return false;
        }
    }

    public async Task<DateTime?> GetLastBackupAtAsync()
    {
        var value = await GetAsync(AppSettingKeys.LastBackupAt);
        return DateTime.TryParse(value, CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var utc)
            ? utc
            : null;
    }

    public Task SetLastBackupAtAsync(DateTime utc) => SetAsync(AppSettingKeys.LastBackupAt, FormatBackupDate(utc));

    public async Task<string> GetHomeTitleAsync() =>
        HomeTitle.Normalize(await GetAsync(AppSettingKeys.HomeTitle)) ?? HomeTitle.Default;

    public async Task<string> SetHomeTitleAsync(string? title)
    {
        var normalized = HomeTitle.Normalize(title);
        if (normalized is null || normalized == HomeTitle.Default)
        {
            await Connection.DeleteAsync<AppSettingRecord>(AppSettingKeys.HomeTitle);
            return HomeTitle.Default;
        }

        await SetAsync(AppSettingKeys.HomeTitle, normalized);
        return normalized;
    }

    public async Task<AppLanguage?> GetLanguageAsync() =>
        AppLocale.ParseCode(await GetAsync(AppSettingKeys.Language));

    public async Task SetLanguageAsync(AppLanguage? language)
    {
        if (language is null)
        {
            await Connection.DeleteAsync<AppSettingRecord>(AppSettingKeys.Language);
            return;
        }

        await SetAsync(AppSettingKeys.Language, AppLocale.Code(language.Value));
    }

    public async Task<(bool Enabled, TimeSpan Timeout)> GetAppLockAsync() =>
        (AppLockPolicy.ParseEnabled(await GetAsync(AppSettingKeys.AppLock)),
            AppLockPolicy.ParseTimeout(await GetAsync(AppSettingKeys.AppLockTimeout)));

    public Task SetAppLockEnabledAsync(bool enabled) => SetAsync(AppSettingKeys.AppLock, enabled ? "1" : "0");

    public Task SetAppLockTimeoutAsync(TimeSpan timeout)
    {
        if (!AppLockPolicy.TimeoutOptions.Contains(timeout))
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        return SetAsync(AppSettingKeys.AppLockTimeout, AppLockPolicy.FormatTimeout(timeout));
    }

    /// <summary>Formato ISO 8601 en UTC con que se guarda <see cref="AppSettingKeys.LastBackupAt"/>.</summary>
    internal static string FormatBackupDate(DateTime utc) =>
        RecordMapping.ToUtcForStorage(utc).ToString("O", CultureInfo.InvariantCulture);
}
