using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using PiRadar.App.Services;

namespace PiRadar.App;

// SingleTop: una imagen compartida reutiliza esta pantalla en vez de abrir otra copia de la app (ShareReceiverActivity).
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	private AppLockState? _appLock;
	private Android.Views.View? _privacyCover;

	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);
		_appLock = IPlatformApplication.Current?.Services.GetService<AppLockState>();
		if (_appLock is not null)
		{
			_appLock.Changed += OnAppLockChanged;
			_appLock.LockScreenShown += OnLockScreenShown;
		}

		UpdateRecentsScreenshot();
	}

	protected override void OnStop()
	{
		// Con el bloqueo activado, una vista opaca tapa la app: también cubre "apps recientes" antes de Android 13.
		if (_appLock is { NeedsPrivacyCover: true } && _privacyCover is null)
		{
			_privacyCover = new Android.Views.View(this);
			_privacyCover.SetBackgroundColor(Android.Graphics.Color.Argb(255, 0x00, 0x69, 0x5C));
			AddContentView(_privacyCover, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
		}

		base.OnStop();
	}

	protected override void OnResume()
	{
		// base primero: dispara Window.Resumed, que decide si hay que bloquear.
		base.OnResume();
		if (_appLock is { IsLocked: true, LockScreenDrawn: false })
		{
			// Bloqueada: la cubierta se queda hasta que la pantalla de bloqueo esté dibujada (o 2 s).
			_ = Task.Delay(2000).ContinueWith(t => RunOnUiThread(RemovePrivacyCover));
		}
		else
		{
			RemovePrivacyCover();
		}
	}

	protected override void OnDestroy()
	{
		if (_appLock is not null)
		{
			_appLock.Changed -= OnAppLockChanged;
			_appLock.LockScreenShown -= OnLockScreenShown;
		}

		base.OnDestroy();
	}

	private void OnAppLockChanged() => RunOnUiThread(UpdateRecentsScreenshot);

	private void OnLockScreenShown() => RunOnUiThread(RemovePrivacyCover);

	private void RemovePrivacyCover()
	{
		if (_privacyCover is null)
		{
			return;
		}

		(_privacyCover.Parent as ViewGroup)?.RemoveView(_privacyCover);
		_privacyCover.Dispose();
		_privacyCover = null;
	}

	// Android 13+: sin captura en "apps recientes" mientras el bloqueo está activado.
	private void UpdateRecentsScreenshot()
	{
		if (OperatingSystem.IsAndroidVersionAtLeast(33))
		{
			SetRecentsScreenshotEnabled(!(_appLock?.Enabled ?? false));
		}
	}
}
