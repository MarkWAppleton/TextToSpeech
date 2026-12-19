using System;
using System.Collections.Generic;
using System.Windows;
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
	/// Tests for SettingsViewModel, created through SettingsView (the view
	/// model is the view's DataContext).
	///
	/// Not covered: SpeechTestButtonCommandMethod would speak the test text
	/// out loud.
	/// </summary>
	[Collection("ViewModelTests")]
	public class SettingsViewModelTests
	{
		private static SpeechSettings CreateSettings()
		{
			SpeechSettings settings = new SpeechSettings()
			{
				Voice = "",
				Rate = 1.6,
				Volume = 1,
				Engine = EnumSpeechEngine.Legacy,
			};
			settings.SetHotkey(EnumFeature.Speak, new Hotkey(Keys.NumPad9, Modifiers.Control));
			settings.SetHotkey(EnumFeature.InstantScreenshot, new Hotkey(Keys.NumPad8, Modifiers.Control));
			settings.SetHotkey(EnumFeature.SetScreenshotLocation, new Hotkey(Keys.NumPad5, Modifiers.Control));
			settings.SetHotkey(EnumFeature.SpeakScreenshot, new Hotkey(Keys.NumPad6, Modifiers.Control));
			return settings;
		}

		private static SettingsViewModel CreateViewModel(out SettingsView view)
		{
			view = new SettingsView(CreateSettings());
			return Assert.IsType<SettingsViewModel>(view.DataContext);
		}

		[Fact]
		public void Constructor_WorksOnShallowCloneOfPassedSettings()
		{
			StaThreadHelper.Run(() =>
			{
				SpeechSettings settings = CreateSettings();
				SettingsView view = new SettingsView(settings);
				SettingsViewModel viewModel = Assert.IsType<SettingsViewModel>(view.DataContext);

				Assert.NotSame(settings, viewModel.Settings);
				Assert.Equal(settings.Voice, viewModel.Settings.Voice);
				Assert.Equal(settings.Rate, viewModel.Settings.Rate);
				Assert.Equal(settings.Volume, viewModel.Settings.Volume);
				Assert.Equal(settings.Engine, viewModel.Settings.Engine);
			});
		}

		[Fact]
		public void Constructor_ExposesEnumDictionariesForBinding()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;

				Assert.Equal(2, viewModel.Engines.Count);
				Assert.True(viewModel.Engines.ContainsKey(EnumSpeechEngine.Legacy));
				Assert.True(viewModel.Engines.ContainsKey(EnumSpeechEngine.Windows10));
				Assert.Contains(Modifiers.Control, (IEnumerable<Modifiers>)viewModel.Modifiers.Keys);
				Assert.Contains(Keys.NumPad9, (IEnumerable<Keys>)viewModel.Keys.Keys);
			});
		}

		[Fact]
		public void Voices_ReturnsAtLeastOneInstalledVoice()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;

				Assert.NotEmpty(viewModel.Voices);
			});
		}

		[Fact]
		public void SelectedEngine_Setter_UpdatesEngineAndPicksFirstVoice()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;

				viewModel.SelectedEngine = EnumSpeechEngine.Legacy;

				Assert.Equal(EnumSpeechEngine.Legacy, viewModel.Settings.Engine);
				Assert.Equal(viewModel.Voices[0], viewModel.Settings.Voice);
			});
		}

		[Fact]
		public void ErrorString_Setter_NotifiesAndDrivesValidationErrorVisibility()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;
				List<string> notified = new List<string>();
				viewModel.PropertyChanged += (sender, args) => notified.Add(args.PropertyName);

				Assert.Equal(Visibility.Collapsed, viewModel.ValidationErrorVisilibity);
				viewModel.ErrorString = "something failed";

				Assert.Equal(Visibility.Visible, viewModel.ValidationErrorVisilibity);
				Assert.Contains(nameof(SettingsViewModel.ErrorString), notified);
				Assert.Contains(nameof(SettingsViewModel.ValidationErrorVisilibity), notified);

				viewModel.ErrorString = "";
				Assert.Equal(Visibility.Collapsed, viewModel.ValidationErrorVisilibity);
			});
		}

		[Fact]
		public void CancelButtonCommand_ExecutesCloseActionWithoutSaving()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;
				bool closed = false;
				viewModel.CloseAction = () => closed = true;
				string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
				try
				{
					viewModel.Settings.Rate = 9.9;
					viewModel.CancelButtonCommandMethod(null);

					Assert.True(closed);
					Assert.Null(view.SpeechSettings);
					Assert.Equal(original, TextToSpeech.Properties.Settings.Default.SpeechSettings);
				}
				finally
				{
					TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
					TextToSpeech.Properties.Settings.Default.Save();
				}
			});
		}

		[Fact]
		public void OkButtonCommand_DuplicateHotkeys_ShowsErrorAndDoesNotSaveOrClose()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;
				bool closed = false;
				viewModel.CloseAction = () => closed = true;
				string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
				try
				{
					viewModel.InstanctScreenshotKey = viewModel.SpeakKey;

					viewModel.OkButtonCommandMethod(null);

					Assert.Equal("All Hotkeys must be unique.", viewModel.ErrorString);
					Assert.Equal(Visibility.Visible, viewModel.ValidationErrorVisilibity);
					Assert.Null(view.SpeechSettings);
					Assert.False(closed);
				}
				finally
				{
					TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
					TextToSpeech.Properties.Settings.Default.Save();
				}
			});
		}

		[Fact]
		public void OkButtonCommand_ValidSettings_SavesCloneToViewAndCloses()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;
				bool closed = false;
				viewModel.CloseAction = () => closed = true;
				string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
				try
				{
					viewModel.Settings.Rate = 3.3;

					viewModel.OkButtonCommandMethod(null);

					Assert.Equal("", viewModel.ErrorString);
					Assert.NotNull(view.SpeechSettings);
					Assert.Equal(3.3, view.SpeechSettings.Rate);
					Assert.NotSame(viewModel.Settings, view.SpeechSettings);
					Assert.True(closed);
				}
				finally
				{
					// Restores both the in-memory value and the stored file.
					TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
					TextToSpeech.Properties.Settings.Default.Save();
				}
			});
		}

		[Fact]
		public void ApplyButtonCommand_ValidSettings_SavesCloneWithoutClosing()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;
				bool closed = false;
				viewModel.CloseAction = () => closed = true;
				string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
				try
				{
					viewModel.Settings.Volume = 0.5;

					viewModel.ApplyButtonCommandMethod(null);

					Assert.Equal("", viewModel.ErrorString);
					Assert.NotNull(view.SpeechSettings);
					Assert.Equal(0.5, view.SpeechSettings.Volume);
					Assert.False(closed);
				}
				finally
				{
					TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
					TextToSpeech.Properties.Settings.Default.Save();
				}
			});
		}

		[Fact]
		public void OkButtonCommand_SavesVersionedPayloadWithEnumNames()
		{
			StaThreadHelper.Run(() =>
			{
				CreateViewModel(out SettingsView view);
				SettingsViewModel viewModel = view.DataContext as SettingsViewModel;
				string original = TextToSpeech.Properties.Settings.Default.SpeechSettings;
				try
				{
					viewModel.OkButtonCommandMethod(null);

					string saved = TextToSpeech.Properties.Settings.Default.SpeechSettings;
					Assert.Contains("\"SchemaVersion\":1", saved);
					Assert.Contains("\"Speak\":", saved);
					Assert.Contains("\"Legacy\"", saved);
					Assert.DoesNotContain("\"Engine\":0", saved);
					SettingsLoadResult<SpeechSettings> loaded = JsonUtility.LoadSettings(saved, SpeechSettings.CreateDefault());
					Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
				}
				finally
				{
					TextToSpeech.Properties.Settings.Default.SpeechSettings = original;
					TextToSpeech.Properties.Settings.Default.Save();
				}
			});
		}
	}
}
