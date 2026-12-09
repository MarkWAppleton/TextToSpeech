using System;
using TextToSpeech.Hotkeys;
using TextToSpeech.Model;
using TextToSpeech.SpeechManager;
using TextToSpeech.Tests.TestHelpers;
using TextToSpeech.Utility;
using TextToSpeech.ViewModels;
using TextToSpeech.Views;
using Xunit;

namespace TextToSpeech.Tests.ViewModels
{
	/// <summary>
	/// Tests for MainWindowViewModel. The view model is created by the
	/// MainWindow constructor and exposed as its DataContext, so the tests
	/// use that instance instead of building a second one (which would
	/// register the global hotkeys twice).
	///
	/// Not covered here:
	/// - Speak/InstantScreenshot hotkey methods: they drive real OS input
	///   (SendKeys, snipping dialog, clipboard) and must not be fired from tests.
	/// - SettingsButtonCommandMethod/ImageProcessingSettingsButtonCommandMethod/
	///   AboutCommandMethod: they block on modal dialogs.
	/// </summary>
	[Collection("ViewModelTests")]
	public class MainWindowViewModelTests
	{
		/// <summary>
		/// Creates the view model through MainWindow on the STA thread. The
		/// serialised speech settings are reset first so the result is
		/// deterministic regardless of test order.
		/// </summary>
		private static MainWindow CreateViewModel(out MainWindowViewModel viewModel)
		{
			TextToSpeech.Properties.Settings.Default.SpeechSettings = "";
			MainWindow mainWindow = new MainWindow();
			viewModel = Assert.IsType<MainWindowViewModel>(mainWindow.DataContext);
			return mainWindow;
		}

		[Fact]
		public void Constructor_EmptySettingsJson_LoadsFallbackSettings()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out MainWindowViewModel viewModel);

				Assert.Equal(1.6, viewModel.Settings.Rate);
				Assert.Equal(1, viewModel.Settings.Volume);
				Assert.Equal("", viewModel.Settings.Voice);
				Assert.Equal(EnumSpeechEngine.Legacy, viewModel.Settings.Engine);
			});
		}

		[Fact]
		public void Constructor_AddsDefaultHotkeys_ForEverySupportedFeature()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out MainWindowViewModel viewModel);

				Assert.Equal(4, viewModel.Hotkeys.Count);
				Assert.Equal(Keys.NumPad9, viewModel.Hotkeys[EnumFeature.Speak].Key);
				Assert.Equal(Modifiers.Control, viewModel.Hotkeys[EnumFeature.Speak].Modifier);
				Assert.Equal(Keys.NumPad8, viewModel.Hotkeys[EnumFeature.InstantScreenshot].Key);
				Assert.Equal(Modifiers.Control, viewModel.Hotkeys[EnumFeature.InstantScreenshot].Modifier);
				Assert.Equal(Keys.NumPad5, viewModel.Hotkeys[EnumFeature.SetScreenshotLocation].Key);
				Assert.Equal(Modifiers.Control, viewModel.Hotkeys[EnumFeature.SetScreenshotLocation].Modifier);
				Assert.Equal(Keys.NumPad6, viewModel.Hotkeys[EnumFeature.SpeakScreenshot].Key);
				Assert.Equal(Modifiers.Control, viewModel.Hotkeys[EnumFeature.SpeakScreenshot].Modifier);
			});
		}

		[Fact]
		public void Hotkeys_Property_ReturnsSettingsHotkeyDictionary()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out MainWindowViewModel viewModel);

				Assert.Same(viewModel.Settings.Hotkeys, viewModel.Hotkeys);
			});
		}

		[Fact]
		public void Constructor_ExposesTrayMenuCommands()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out MainWindowViewModel viewModel);

				Assert.NotNull(viewModel.SettingsButtonCommand);
				Assert.NotNull(viewModel.ImageProcessingSettingsButtonCommand);
				Assert.NotNull(viewModel.AboutCommand);
				Assert.NotNull(viewModel.ClostCommand);
			});
		}

		[Fact]
		public void CloseCommand_ExecutesCloseAction()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out MainWindowViewModel viewModel);
				bool closed = false;
				viewModel.CloseAction = () => closed = true;

				viewModel.ClostCommand.Execute(null);

				Assert.True(closed);
			});
		}

		/// <summary>
		/// Crash-fix guard: degenerate saved regions (empty setting, the
		/// literal "null", zero-size region) must be rejected silently instead
		/// of crashing the capture.
		/// </summary>
		[Fact]
		public void ReadScreenshotHotkeyMethod_DegenerateRegions_AreSilentNoOps()
		{
			string[] degenerateRegions = new string[]
			{
				"",
				"null",
				"{\"XCoordinate\":0,\"YCoordinate\":0,\"Width\":0,\"Height\":0}",
				"not json at all",
			};

			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out MainWindowViewModel viewModel);
				string original = TextToSpeech.Properties.Settings.Default.ScreenshotSettings;
				try
				{
					foreach (string region in degenerateRegions)
					{
						TextToSpeech.Properties.Settings.Default.ScreenshotSettings = region;
						Exception exception = Record.Exception(() => viewModel.ReadScreenshotHotkeyMethod(this, EventArgs.Empty));
						Assert.Null(exception);
					}
				}
				finally
				{
					TextToSpeech.Properties.Settings.Default.ScreenshotSettings = original;
				}
			});
		}
	}
}
