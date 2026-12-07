using PiRadar.Core.Domain;

namespace PiRadar.Core.Abstractions;

/// <summary>Preferencias de la app guardadas en la BD.</summary>
public interface ISettingsRepository
{
    Task<string?> GetAsync(string key);

    Task SetAsync(string key, string value);

    /// <summary>Moneda de la vista consolidada; COP si no está definida.</summary>
    Task<Currency> GetBaseCurrencyAsync();

    Task SetBaseCurrencyAsync(Currency currency);

    /// <summary>
    /// Monedas en uso: las guardadas (COP y USD si no hay lista), más la base y toda moneda con movimientos. La base va
    /// primero y el resto en el orden del enum. Nunca lanza por códigos desconocidos.
    /// </summary>
    Task<IReadOnlyList<Currency>> GetCurrenciesInUseAsync();

    /// <summary>Monedas que tienen al menos un movimiento (esas no se pueden quitar de la lista), en el orden del enum.</summary>
    Task<IReadOnlyList<Currency>> GetCurrenciesWithTransactionsAsync();

    /// <summary>Guarda la lista; la base siempre se conserva. Una lista vacía lanza <see cref="DomainValidationException"/>.</summary>
    Task SetCurrenciesInUseAsync(IEnumerable<Currency> currencies);

    /// <summary>Para una BD recién creada: moneda base = <paramref name="currency"/> y lista de monedas solo con ella.</summary>
    Task ApplyInitialCurrencyAsync(Currency currency);

    /// <summary>Fecha UTC del último respaldo exportado, o <c>null</c> si nunca se ha hecho.</summary>
    Task<DateTime?> GetLastBackupAtAsync();

    Task SetLastBackupAtAsync(DateTime utc);

    /// <summary>Título de la pantalla de inicio; <see cref="HomeTitle.Default"/> si no se ha cambiado.</summary>
    Task<string> GetHomeTitleAsync();

    /// <summary>
    /// Guarda el título normalizado (<see cref="HomeTitle.Normalize"/>). Vacío o igual al predeterminado vuelve al
    /// predeterminado. Devuelve el título que queda.
    /// </summary>
    Task<string> SetHomeTitleAsync(string? title);

    /// <summary>Idioma elegido por el usuario, o <c>null</c> para seguir el idioma del dispositivo.</summary>
    Task<AppLanguage?> GetLanguageAsync();

    /// <summary><c>null</c> vuelve a seguir el idioma del dispositivo.</summary>
    Task SetLanguageAsync(AppLanguage? language);

    /// <summary>Bloqueo de la app: activado (sin fila, no) y tiempo en segundo plano (sin fila o valor raro, 60 s).</summary>
    Task<(bool Enabled, TimeSpan Timeout)> GetAppLockAsync();

    Task SetAppLockEnabledAsync(bool enabled);

    /// <summary>Un tiempo que no esté entre las opciones válidas lanza <see cref="ArgumentOutOfRangeException"/>.</summary>
    Task SetAppLockTimeoutAsync(TimeSpan timeout);
}
