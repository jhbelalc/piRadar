using Android.Content;
using AndroidX.Biometric;
using AndroidX.Core.Content;
using AndroidX.Fragment.App;
using Java.Lang;
using Java.Util.Concurrent;
using PiRadar.App.Services;

namespace PiRadar.App;

/// <summary>Huella, rostro o PIN/patrón/contraseña del teléfono con <c>BiometricPrompt</c> de AndroidX.</summary>
public sealed class AndroidDeviceAuthenticator : IDeviceAuthenticator
{
    private const int Authenticators = BiometricManager.Authenticators.BiometricWeak
        | BiometricManager.Authenticators.DeviceCredential;

    public Task<DeviceAuthAvailability> GetAvailabilityAsync()
    {
        var context = Platform.AppContext;
        var result = BiometricManager.From(context).CanAuthenticate(Authenticators);
        var availability = result switch
        {
            BiometricManager.BiometricSuccess => DeviceAuthAvailability.Available,
            BiometricManager.BiometricErrorNoneEnrolled => DeviceAuthAvailability.NotConfigured,
            _ => DeviceAuthAvailability.Unsupported,
        };
        return Task.FromResult(availability);
    }

    public async Task<DeviceAuthResult> AuthenticateAsync(string reason, CancellationToken ct = default)
    {
        if (await GetAvailabilityAsync() != DeviceAuthAvailability.Available)
        {
            return DeviceAuthResult.Unavailable;
        }

        if (Platform.CurrentActivity is not FragmentActivity activity)
        {
            return DeviceAuthResult.Unavailable;
        }

        // Si la Activity no está al menos iniciada, está terminando o ya guardó su estado, AndroidX sale sin llamar al
        // callback y la tarea no terminaría nunca: se trata como cancelado y la pantalla de bloqueo lo reintenta al volver.
        var ready = await MainThread.InvokeOnMainThreadAsync(() =>
            activity.Lifecycle.CurrentState.IsAtLeast(AndroidX.Lifecycle.Lifecycle.State.Started!)
            && !activity.IsFinishing
            && !activity.SupportFragmentManager.IsStateSaved);
        if (!ready)
        {
            return DeviceAuthResult.Cancelled;
        }

        var completion = new TaskCompletionSource<DeviceAuthResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        BiometricPrompt? prompt = null;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            var callback = new Callback(completion);
            prompt = new BiometricPrompt(activity, ContextCompat.GetMainExecutor(activity)!, callback);
            // Sin botón negativo: no se permite junto con DEVICE_CREDENTIAL.
            var info = new BiometricPrompt.PromptInfo.Builder()
                .SetTitle("piRadar")!
                .SetSubtitle(reason)!
                .SetAllowedAuthenticators(Authenticators)!
                .Build();
            prompt.Authenticate(info);
        });

        using var registration = ct.Register(() =>
        {
            MainThread.BeginInvokeOnMainThread(() => prompt?.CancelAuthentication());
            completion.TrySetResult(DeviceAuthResult.Cancelled);
        });
        return await completion.Task;
    }

    private sealed class Callback(TaskCompletionSource<DeviceAuthResult> completion) : BiometricPrompt.AuthenticationCallback
    {
        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result) =>
            completion.TrySetResult(DeviceAuthResult.Success);

        // Un intento fallido (huella no reconocida) no termina: el sistema deja reintentar.
        public override void OnAuthenticationFailed()
        {
        }

        public override void OnAuthenticationError(int errorCode, ICharSequence errString)
        {
            var result = errorCode switch
            {
                BiometricPrompt.ErrorUserCanceled or BiometricPrompt.ErrorCanceled or BiometricPrompt.ErrorNegativeButton
                    => DeviceAuthResult.Cancelled,
                BiometricPrompt.ErrorNoBiometrics or BiometricPrompt.ErrorHwNotPresent
                    or BiometricPrompt.ErrorHwUnavailable or BiometricPrompt.ErrorNoDeviceCredential
                    => DeviceAuthResult.Unavailable,
                _ => DeviceAuthResult.Failed,
            };
            completion.TrySetResult(result);
        }
    }
}
