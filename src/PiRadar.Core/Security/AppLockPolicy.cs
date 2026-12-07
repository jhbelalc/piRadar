namespace PiRadar.Core.Security;

/// <summary>Reglas del bloqueo de la app (sin plataforma): tiempos válidos, lectura de la preferencia y cuándo bloquear.</summary>
public static class AppLockPolicy
{
    /// <summary>Tiempo en segundo plano a partir del cual se vuelve a pedir autenticación.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Tope mínimo cuando la app salió por un flujo propio (cámara, selector de archivos, menú de compartir): volver de ahí
    /// no debe pedir autenticación enseguida, pero tampoco dejar la app abierta para siempre.
    /// </summary>
    public static readonly TimeSpan ExternalFlowMinimum = TimeSpan.FromSeconds(300);

    /// <summary>Tiempo que se usa al volver: el elegido, o al menos <see cref="ExternalFlowMinimum"/> si salió por un flujo propio.</summary>
    public static TimeSpan EffectiveTimeout(TimeSpan timeout, bool externalFlow) =>
        externalFlow && timeout < ExternalFlowMinimum ? ExternalFlowMinimum : timeout;

    /// <summary>Opciones válidas: inmediatamente, 1 minuto y 5 minutos.</summary>
    public static IReadOnlyList<TimeSpan> TimeoutOptions { get; } =
        [TimeSpan.Zero, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(300)];

    /// <summary>"1" ⇒ activado; cualquier otro valor o ninguno ⇒ desactivado.</summary>
    public static bool ParseEnabled(string? value) => value?.Trim() == "1";

    /// <summary>Segundos guardados; un valor ausente, no numérico o fuera de las opciones da el predeterminado.</summary>
    public static TimeSpan ParseTimeout(string? value)
    {
        if (int.TryParse(value?.Trim(), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var seconds))
        {
            var timeout = TimeSpan.FromSeconds(seconds);
            if (TimeoutOptions.Contains(timeout))
            {
                return timeout;
            }
        }

        return DefaultTimeout;
    }

    /// <summary>Valor que se guarda para un tiempo (segundos).</summary>
    public static string FormatTimeout(TimeSpan timeout) =>
        ((int)timeout.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// ¿Hay que bloquear al volver a primer plano? Sin hora de segundo plano no; con tiempo 0 siempre; si el reloj
    /// retrocedió, sí (por seguridad).
    /// </summary>
    public static bool ShouldLock(bool enabled, TimeSpan timeout, DateTime? backgroundedAtUtc, DateTime nowUtc)
    {
        if (!enabled || backgroundedAtUtc is null)
        {
            return false;
        }

        var elapsed = nowUtc - backgroundedAtUtc.Value;
        if (elapsed < TimeSpan.Zero)
        {
            return true;
        }

        return timeout <= TimeSpan.Zero || elapsed >= timeout;
    }
}
