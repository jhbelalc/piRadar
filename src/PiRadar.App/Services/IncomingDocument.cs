namespace PiRadar.App.Services;

/// <summary>
/// Archivo compartido desde otra app (imagen o PDF), a la espera de que <c>ScanReceipt</c> lo lea; qué es se decide por
/// sus bytes (<c>DocumentKindDetector</c>), no por el tipo MIME. Solo en memoria. Es estático porque la plataforma lo
/// entrega antes de que exista la app Blazor (arranque en frío). Sin bytes = no se pudo leer: la pantalla muestra su
/// error de siempre.
/// </summary>
public static class IncomingDocument
{
    private static byte[]? _document;

    /// <summary>Llegó un archivo. Se dispara en el hilo de quien lo entrega.</summary>
    public static event Action? Arrived;

    public static bool IsWaiting => Volatile.Read(ref _document) is not null;

    public static void Set(byte[] document)
    {
        Volatile.Write(ref _document, document);
        Arrived?.Invoke();
    }

    /// <summary>Entrega el archivo una sola vez.</summary>
    public static byte[]? Take() => Interlocked.Exchange(ref _document, null);
}
