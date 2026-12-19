using System;
using System.Collections.Generic;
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
		/// Degenerate saved regions (empty, the literal "null", zero-size) are
		/// rejected silently.
		/// </summary>
		[Fact]
		public void ReadScreenshotHotkeyMethod_DegenerateRegions_AreSilentNoOps()
		{
			string[] degenerateRegions = new string[] { "", "null", "{\"XCoordinate\":0,\"YCoordinate\":0,\"Width\":0,\"Height\":0}", "not json at all" };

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
					TextToSpeech.Properties.Settings.Default.Save();
				}
			});
		}

		/// <summary>
		/// Settings-load behaviour, tested via the static LoadSpeechSettings.
		/// </summary>
		[Fact]
		public void LoadSpeechSettings_EmptyJson_ReturnsDefaultsWithoutError()
		{
			List<string> errors = new List<string>();

			SpeechSettings settings = MainWindowViewModel.LoadSpeechSettings("", errors.Add);

			Assert.Equal(SpeechSettings.DefaultRate, settings.Rate);
			Assert.Equal(SpeechSettings.DefaultVolume, settings.Volume);
			Assert.Empty(errors);
		}

		[Fact]
		public void LoadSpeechSettings_LegacyPayload_ClampsOutOfRangeValues()
		{
			List<string> errors = new List<string>();
			string legacyJson = "{\"Rate\":999,\"Volume\":50,\"Engine\":0,\"Hotkeys\":{\"0\":{\"Key\":83,\"Modifier\":2}}}";

			SpeechSettings settings = MainWindowViewModel.LoadSpeechSettings(legacyJson, errors.Add);

			Assert.Equal(2, settings.Rate);
			Assert.Equal(1, settings.Volume);
			Assert.Equal(SettingsJson.CurrentSchemaVersion, settings.SchemaVersion);
			Assert.Equal(Keys.NumPad9, settings.Hotkeys[EnumFeature.Speak].Key);
			Assert.Empty(errors);
		}

		[Fact]
		public void LoadSpeechSettings_CorruptPayload_UsesDefaultsAndSurfacesError()
		{
			List<string> errors = new List<string>();

			SpeechSettings settings = MainWindowViewModel.LoadSpeechSettings("{not json", errors.Add);

			Assert.Equal(SpeechSettings.DefaultRate, settings.Rate);
			Assert.Single(errors);
			Assert.Contains("could not be loaded", errors[0]);
		}

		[Fact]
		public void LoadSpeechSettings_CorruptPayload_DoesNotTouchStoredFile()
		{
			string corrupt = "{not json";
			string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
			try
			{
				TextToSpeech.Properties.Settings.Default.SpeechSettings = corrupt;

				MainWindowViewModel.LoadSpeechSettings(corrupt, _ => { });

				// A failed load leaves the stored payload untouched.
				Assert.Equal(corrupt, TextToSpeech.Properties.Settings.Default.SpeechSettings);
			}
			finally
			{
				TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
				TextToSpeech.Properties.Settings.Default.Save();
			}
		}

		[Fact]
		public void LoadSpeechSettings_NewerSchemaPayload_DoesNotTouchStoredFile()
		{
			string newer = "{\"SchemaVersion\":99,\"Rate\":1.6}";
			string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
			try
			{
				TextToSpeech.Properties.Settings.Default.SpeechSettings = newer;

				List<string> errors = new List<string>();
				SpeechSettings settings = MainWindowViewModel.LoadSpeechSettings(newer, errors.Add);

				Assert.Equal(SpeechSettings.DefaultRate, settings.Rate);
				Assert.Single(errors);
				Assert.Equal(newer, TextToSpeech.Properties.Settings.Default.SpeechSettings);
			}
			finally
			{
				TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
				TextToSpeech.Properties.Settings.Default.Save();
			}
		}

		[Fact]
		public void LoadSpeechSettings_LegacyPayload_RewritesStoredFileInCurrentFormat()
		{
			List<string> errors = new List<string>();
			string legacyJson = "{\"Rate\":1.6,\"Volume\":1,\"Engine\":0,\"Hotkeys\":{\"0\":{\"Key\":83,\"Modifier\":2}}}";
			string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
			try
			{
				TextToSpeech.Properties.Settings.Default.SpeechSettings = legacyJson;

				SpeechSettings settings = MainWindowViewModel.LoadSpeechSettings(legacyJson, errors.Add);

				string migrated = TextToSpeech.Properties.Settings.Default.SpeechSettings;
				Assert.NotEqual(legacyJson, migrated);
				Assert.Contains("\"SchemaVersion\":1", migrated);
				Assert.Contains("\"Speak\":", migrated);
				Assert.DoesNotContain("\"Hotkeys\":{\"0\":", migrated);
				Assert.Equal(Keys.NumPad9, settings.Hotkeys[EnumFeature.Speak].Key);
				Assert.Empty(errors);

				// And the migrated file loads back cleanly without another migration.
				SettingsLoadResult<SpeechSettings> reloaded = JsonUtility.LoadSettings(migrated, SpeechSettings.CreateDefault());
				Assert.False(reloaded.RequiresMigration);
			}
			finally
			{
				TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
				TextToSpeech.Properties.Settings.Default.Save();
			}
		}
	}
}
