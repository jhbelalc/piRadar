namespace PiRadar.Data;

public static class AppSettingKeys
{
    /// <summary>Moneda de la vista consolidada (código ISO, p. ej. <c>COP</c>).</summary>
    public const string BaseCurrency = "BaseCurrency";

    /// <summary>Monedas que el usuario usa, códigos ISO separados por coma (<c>COP,USD</c>). Sin fila: COP y USD.</summary>
    public const string Currencies = "Currencies";

    /// <summary>Fecha UTC (ISO 8601) del último respaldo exportado.</summary>
    public const string LastBackupAt = "LastBackupAt";

    /// <summary>Tema de la interfaz: <c>System</c>, <c>Light</c> o <c>Dark</c>.</summary>
    public const string Theme = "Theme";

    /// <summary>Título de la pantalla de inicio elegido por el usuario; sin fila, <c>HomeTitle.Default</c>.</summary>
    public const string HomeTitle = "HomeTitle";

    /// <summary>Idioma elegido: <c>es</c> o <c>en</c>; sin fila, el idioma del dispositivo.</summary>
    public const string Language = "Language";

    /// <summary>Bloqueo de la app con la seguridad del teléfono: <c>1</c> activado; sin fila, desactivado.</summary>
    public const string AppLock = "AppLock";

    /// <summary>Segundos en segundo plano antes de volver a pedir autenticación (0, 60 o 300); sin fila, 60.</summary>
    public const string AppLockTimeout = "AppLockTimeout";

    /// <summary>Si es <c>1</c>, el usuario ya cerró o atendió el aviso de Inicio sobre el bloqueo de la app.</summary>
    public const string AppLockTipDismissed = "AppLockTipDismissed";
}
