using Foundation;
using LocalAuthentication;
using PiRadar.App.Services;

namespace PiRadar.App;

/// <summary>Face ID / Touch ID con caída al código del teléfono (<c>DeviceOwnerAuthentication</c>).</summary>
public sealed class IosDeviceAuthenticator : IDeviceAuthenticator
{
    public Task<DeviceAuthAvailability> GetAvailabilityAsync()
    {
        using var context = new LAContext();
        if (context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthentication, out var error))
        {
            return Task.FromResult(DeviceAuthAvailability.Available);
        }

        var availability = error is not null && (LAStatus)(long)error.Code == LAStatus.PasscodeNotSet
            ? DeviceAuthAvailability.NotConfigured
            : DeviceAuthAvailability.Unsupported;
        return Task.FromResult(availability);
    }

    public async Task<DeviceAuthResult> AuthenticateAsync(string reason, CancellationToken ct = default)
    {
        // Contexto nuevo por intento: uno reutilizado recuerda una autenticación anterior.
        using var context = new LAContext();
        if (!context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthentication, out _))
        {
            return DeviceAuthResult.Unavailable;
        }

        try
        {
            using var registration = ct.Register(context.Invalidate);
            var (success, error) = await context.EvaluatePolicyAsync(LAPolicy.DeviceOwnerAuthentication, reason);
            if (success)
            {
                return DeviceAuthResult.Success;
            }

            return Classify(error);
        }
        catch (NSErrorException ex)
        {
            return Classify(ex.Error);
        }
    }

    private static DeviceAuthResult Classify(NSError? error)
    {
        if (error is null)
        {
            return DeviceAuthResult.Failed;
        }

        return (LAStatus)(long)error.Code switch
        {
            LAStatus.UserCancel or LAStatus.SystemCancel or LAStatus.AppCancel => DeviceAuthResult.Cancelled,
            LAStatus.PasscodeNotSet or LAStatus.BiometryNotAvailable or LAStatus.BiometryNotEnrolled
                => DeviceAuthResult.Unavailable,
            _ => DeviceAuthResult.Failed,
        };
    }
}
