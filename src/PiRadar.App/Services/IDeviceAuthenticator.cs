namespace PiRadar.App.Services;

/// <summary>¿Puede el teléfono autenticar al usuario (biometría o código del sistema)?</summary>
public enum DeviceAuthAvailability
{
    Available,

    /// <summary>El teléfono admite autenticación, pero el usuario no tiene bloqueo (código, huella o rostro) configurado.</summary>
    NotConfigured,

    Unsupported,
}

public enum DeviceAuthResult
{
    Success,
    Cancelled,
    Failed,
    Unavailable,
}

/// <summary>
/// Autenticación nativa del sistema (Face ID, huella, rostro o código del teléfono). piRadar no guarda ninguna clave
/// propia ni ve datos biométricos.
/// </summary>
public interface IDeviceAuthenticator
{
    Task<DeviceAuthAvailability> GetAvailabilityAsync();

    /// <summary><paramref name="reason"/> es el texto que muestra la ventana del sistema.</summary>
    Task<DeviceAuthResult> AuthenticateAsync(string reason, CancellationToken ct = default);
}
