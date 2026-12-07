using PiRadar.Core.Abstractions;
using PiRadar.Core.Domain;
using PiRadar.Core.Security;

namespace PiRadar.App.Services;

/// <summary>
/// Estado del bloqueo de la app con la seguridad del teléfono. <see cref="Changed"/> puede dispararse fuera del hilo de
/// Blazor: la interfaz lo consume con <c>InvokeAsync</c>.
/// </summary>
public sealed class AppLockState(ISettingsRepository settings, IDeviceAuthenticator authenticator)
{
    private readonly Lock _gate = new();
    private int _keepUnlocked;
    private DateTime? _backgroundedAtUtc;
    private bool _backgroundedInExternalFlow;
    private bool _skipLockOnNextLoad;
    private bool _noticeShown;
    private bool _lockScreenDrawn;

    public bool Enabled { get; private set; }

    public TimeSpan Timeout { get; private set; } = AppLockPolicy.DefaultTimeout;

    public bool IsLocked { get; private set; }

    /// <summary>El bloqueo está activado pero el teléfono ya no tiene bloqueo configurado: no se bloquea y se avisa.</summary>
    public bool UnavailableNotice { get; private set; }

    public event Action? Changed;

    /// <summary>La ventana está en primer plano (la ventana del sistema solo puede lanzarse así).</summary>
    public bool IsForeground { get; private set; } = true;

    /// <summary>Sube en cada vuelta a primer plano: la pantalla de bloqueo lanza su aviso automático una vez por vuelta.</summary>
    public int ForegroundGeneration { get; private set; }

    /// <summary>La pantalla de bloqueo ya se dibujó (las cubiertas nativas se quitan entonces).</summary>
    public bool LockScreenDrawn
    {
        get { lock (_gate) { return _lockScreenDrawn; } }
    }

    /// <summary>La pantalla de bloqueo acaba de dibujarse; las cubiertas nativas se quitan.</summary>
    public event Action? LockScreenShown;

    public void NotifyLockScreenShown()
    {
        lock (_gate)
        {
            if (!IsLocked)
            {
                return;
            }

            _lockScreenDrawn = true;
        }

        LockScreenShown?.Invoke();
    }

    /// <summary>
    /// Llamar justo antes de un <c>forceLoad</c> intencional (idioma, restauración): la recarga de la UI en el mismo proceso
    /// no debe volver a bloquear. Es de un solo uso; sin ella, <see cref="LoadAsync"/> bloquea siempre que corresponda
    /// (arranque en frío, o Activity recreada con el proceso vivo).
    /// </summary>
    public void SkipLockOnNextLoad()
    {
        lock (_gate)
        {
            _skipLockOnNextLoad = true;
        }
    }

    /// <summary>
    /// ¿Volver ahora bloquearía? (activado, con hora de segundo plano guardada y la política diría que sí). Un documento
    /// compartido no debe procesarse antes del bloqueo.
    /// </summary>
    public bool WouldLockOnReturn()
    {
        lock (_gate)
        {
            return !IsLocked && AppLockPolicy.ShouldLock(Enabled,
                AppLockPolicy.EffectiveTimeout(Timeout, _keepUnlocked > 0 || _backgroundedInExternalFlow),
                _backgroundedAtUtc, DateTime.UtcNow);
        }
    }

    /// <summary>
    /// ¿Tapar la app al pasar a inactiva (miniatura de apps recientes)? No si ya está bloqueada (la pantalla de bloqueo
    /// no muestra datos) ni durante una autenticación propia (taparía la pantalla de bloqueo detrás de Face ID).
    /// </summary>
    public bool NeedsPrivacyCover => Enabled && !IsLocked && Volatile.Read(ref _authenticating) == 0;

    private int _authenticating;

    /// <summary>Lee la preferencia; solo con la BD abierta. Si hay que bloquear, <see cref="IsLocked"/> queda en true.</summary>
    public async Task LoadAsync()
    {
        var (enabled, timeout) = await settings.GetAppLockAsync();
        var available = false;
        if (enabled)
        {
            try
            {
                available = await authenticator.GetAvailabilityAsync() == DeviceAuthAvailability.Available;
            }
            catch
            {
                // Si solo falla la consulta, se bloquea igual: no abrir la app desprotegida. Al desbloquear se revisa de nuevo.
                available = true;
            }
        }

        lock (_gate)
        {
            Enabled = enabled;
            Timeout = timeout;
            var skip = _skipLockOnNextLoad;
            _skipLockOnNextLoad = false;
            var wasLocked = IsLocked;
            // Recarga intencional: conserva lo que había. Si no, bloquea siempre que esté activado y disponible.
            IsLocked = enabled && available && (!skip || wasLocked);
            UnavailableNotice = enabled && !available;
            _backgroundedAtUtc = null;
            if (IsLocked && !wasLocked)
            {
                _lockScreenDrawn = false;
            }
        }

        Changed?.Invoke();
    }

    /// <summary>True una sola vez por arranque si hay que avisar que el bloqueo está activado sin bloqueo en el teléfono.</summary>
    public bool TakeUnavailableNoticeToShow()
    {
        lock (_gate)
        {
            if (!UnavailableNotice || _noticeShown)
            {
                return false;
            }

            _noticeShown = true;
            return true;
        }
    }

    /// <summary>Pide la autenticación del sistema; con éxito quita el bloqueo.</summary>
    public async Task<bool> UnlockAsync()
    {
        var result = await AuthenticateAsync(AppLocale.Pick("Desbloquea piRadar", "Unlock piRadar"));
        if (result == DeviceAuthResult.Unavailable)
        {
            // El teléfono pudo perder su bloqueo con la app en segundo plano: no dejar al usuario fuera de sus datos.
            await DropLockIfUnavailableAsync();
            return false;
        }

        if (result != DeviceAuthResult.Success)
        {
            return false;
        }

        lock (_gate)
        {
            IsLocked = false;
            _lockScreenDrawn = false;
            _backgroundedAtUtc = null;
        }

        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// Si el bloqueo está activado pero el teléfono ya no puede autenticar: se quita el bloqueo, se avisa
    /// (<see cref="UnavailableNotice"/>, y el aviso vuelve a poder mostrarse) y se notifica.
    /// </summary>
    private async Task DropLockIfUnavailableAsync()
    {
        DeviceAuthAvailability availability;
        try
        {
            availability = await authenticator.GetAvailabilityAsync();
        }
        catch
        {
            return;
        }

        lock (_gate)
        {
            if (!Enabled || availability == DeviceAuthAvailability.Available)
            {
                return;
            }

            IsLocked = false;
            _lockScreenDrawn = false;
            UnavailableNotice = true;
            _noticeShown = false;
        }

        Changed?.Invoke();
    }

    /// <summary>Activa o desactiva el bloqueo; en ambos sentidos exige una autenticación correcta antes de guardar.</summary>
    public async Task<bool> SetEnabledAsync(bool on)
    {
        var reason = on
            ? AppLocale.Pick("Confirma para proteger piRadar", "Confirm to protect piRadar")
            : AppLocale.Pick("Confirma para quitar la protección de piRadar", "Confirm to remove piRadar protection");
        // Apagarlo sin bloqueo del teléfono no pide nada: no hay con qué autenticar y la app ya no estaba protegida.
        var canSkip = !on && await authenticator.GetAvailabilityAsync() != DeviceAuthAvailability.Available;
        if (!canSkip && await AuthenticateAsync(reason) != DeviceAuthResult.Success)
        {
            return false;
        }

        await settings.SetAppLockEnabledAsync(on);
        lock (_gate)
        {
            Enabled = on;
            IsLocked = false;
            _lockScreenDrawn = false;
            UnavailableNotice = false;
            _backgroundedAtUtc = null;
        }

        Changed?.Invoke();
        return true;
    }

    public async Task SetTimeoutAsync(TimeSpan timeout)
    {
        await settings.SetAppLockTimeoutAsync(timeout);
        lock (_gate)
        {
            Timeout = timeout;
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// Mientras haya un valor sin liberar (selector de archivos, cámara, menú de compartir, ventana de autenticación),
    /// pasar a segundo plano no cuenta y volver no bloquea.
    /// </summary>
    public IDisposable KeepUnlocked()
    {
        lock (_gate)
        {
            _keepUnlocked++;
        }

        return new Releaser(this);
    }

    /// <summary>
    /// La ventana pasó a segundo plano (<c>Window.Stopped</c>). La hora se guarda siempre: con un flujo propio abierto
    /// (cámara, selector) no se pierde, solo se usa un tiempo mínimo más largo al volver.
    /// </summary>
    public void OnBackgrounded()
    {
        lock (_gate)
        {
            IsForeground = false;
            if (Enabled)
            {
                _backgroundedAtUtc = DateTime.UtcNow;
                _backgroundedInExternalFlow = _keepUnlocked > 0;
            }
        }
    }

    /// <summary>La ventana volvió a primer plano (<c>Window.Resumed</c>).</summary>
    public void OnForegrounded()
    {
        bool locked;
        lock (_gate)
        {
            IsForeground = true;
            ForegroundGeneration++;
            var since = _backgroundedAtUtc;
            var external = _backgroundedInExternalFlow || _keepUnlocked > 0;
            _backgroundedAtUtc = null;
            _backgroundedInExternalFlow = false;
            locked = !IsLocked && !UnavailableNotice
                && AppLockPolicy.ShouldLock(Enabled, AppLockPolicy.EffectiveTimeout(Timeout, external), since, DateTime.UtcNow);
            if (locked)
            {
                IsLocked = true;
                _lockScreenDrawn = false;
            }
        }

        Changed?.Invoke();
        if (locked)
        {
            _ = DropLockIfUnavailableAsync();
        }
    }

    private async Task<DeviceAuthResult> AuthenticateAsync(string reason)
    {
        using var _ = KeepUnlocked();
        Interlocked.Increment(ref _authenticating);
        try
        {
            return await authenticator.AuthenticateAsync(reason);
        }
        finally
        {
            Interlocked.Decrement(ref _authenticating);
        }
    }

    private void Release()
    {
        lock (_gate)
        {
            _keepUnlocked = Math.Max(0, _keepUnlocked - 1);
        }
    }

    private sealed class Releaser(AppLockState owner) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                owner.Release();
            }
        }
    }
}
