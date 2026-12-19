using System;
using System.Windows;
using System.Windows.Threading;
using TextToSpeech.Utility;

namespace TextToSpeech
{
	/// <summary>
	/// Interaction logic for App.xaml
	/// </summary>
	public partial class App : Application
	{
		protected override void OnStartup(StartupEventArgs e)
		{
			base.OnStartup(e);
			SettingsUpgradeService.CreateDefault().UpgradeIfNeeded();
			DispatcherUnhandledException += App_DispatcherUnhandledException;
		}

		private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
		{
			e.Handled = true;
		}
	}
}
