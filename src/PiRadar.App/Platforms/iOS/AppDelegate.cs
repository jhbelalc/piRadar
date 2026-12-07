using Foundation;
using PiRadar.App.Services;
using UIKit;

namespace PiRadar.App;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	private NSObject? _activeObserver;
	private NSObject? _resignObserver;
	private UIView? _privacyCover;
	private bool _subscribed;

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

	public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions)
	{
		// Al abrir o volver a la app: la extensión de compartir pudo dejar una imagen.
		_activeObserver = NSNotificationCenter.DefaultCenter.AddObserver(UIApplication.DidBecomeActiveNotification, notification =>
		{
			// Bloqueada: la cubierta se queda hasta que la pantalla de bloqueo esté dibujada (o 2 s, por si Blazor no dibuja).
			var appLock = IPlatformApplication.Current?.Services.GetService<AppLockState>();
			if (appLock is { IsLocked: true, LockScreenDrawn: false })
			{
				_ = Task.Delay(2000).ContinueWith(t => MainThread.BeginInvokeOnMainThread(HidePrivacyCover));
			}
			else
			{
				HidePrivacyCover();
			}

			ShareInbox.Check();
		});

		// Con el bloqueo activado, la miniatura de "apps recientes" no debe mostrar las cuentas.
		_resignObserver = NSNotificationCenter.DefaultCenter.AddObserver(UIApplication.WillResignActiveNotification, _ => ShowPrivacyCover());
		return base.FinishedLaunching(application, launchOptions!);
	}

	private void ShowPrivacyCover()
	{
		if (!_subscribed && IPlatformApplication.Current?.Services.GetService<AppLockState>() is { } state)
		{
			_subscribed = true;
			state.LockScreenShown += () => MainThread.BeginInvokeOnMainThread(HidePrivacyCover);
		}

		if (_privacyCover is not null || !(IPlatformApplication.Current?.Services.GetService<AppLockState>()?.NeedsPrivacyCover ?? false))
		{
			return;
		}

		var window = UIApplication.SharedApplication.ConnectedScenes
			.OfType<UIWindowScene>()
			.SelectMany(scene => scene.Windows)
			.FirstOrDefault(w => w.IsKeyWindow);
		if (window is null)
		{
			return;
		}

		// Color del tema de la app (teal); opaco para que no se transparente nada.
		_privacyCover = new UIView(window.Bounds)
		{
			BackgroundColor = UIColor.FromRGB(0x00, 0x69, 0x5C),
			AutoresizingMask = UIViewAutoresizing.FlexibleWidth | UIViewAutoresizing.FlexibleHeight,
		};
		window.AddSubview(_privacyCover);
	}

	private void HidePrivacyCover()
	{
		_privacyCover?.RemoveFromSuperview();
		_privacyCover?.Dispose();
		_privacyCover = null;
	}
}
