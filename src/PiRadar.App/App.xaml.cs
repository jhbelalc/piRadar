using PiRadar.App.Services;

namespace PiRadar.App;

public partial class App : Application
{
	private readonly AppLockState _appLock;

	public App(AppLockState appLock)
	{
		_appLock = appLock;
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new MainPage()) { Title = "piRadar" };
		// Bloqueo con la seguridad del teléfono: la hora en que la app pasó a segundo plano decide si se pide al volver.
		window.Stopped += (_, _) => _appLock.OnBackgrounded();
		window.Resumed += (_, _) => _appLock.OnForegrounded();
		return window;
	}
}
