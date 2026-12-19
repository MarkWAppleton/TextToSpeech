using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Windows.Media.Imaging;
using TextToSpeech.Hotkeys;
using TextToSpeech.Model;
using TextToSpeech.Model.ImagePrcessing;
using TextToSpeech.Services;
using TextToSpeech.Services.ImagePrcessingServices;
using TextToSpeech.Services.ImagePrcessingStages;
using TextToSpeech.Services.Interfaces;
using TextToSpeech.SpeechManager;
using TextToSpeech.Utility;
using TextToSpeech.Views;

namespace TextToSpeech.ViewModels
{
	public class MainWindowViewModel : INotifyPropertyChanged
	{
		#region PRIVATE PROPERTIES
		private SpeechSettings _speechSettings;
		private ISpeechManager _speechManager;
		private ICopyTextFromScreenService _copyTextFromScreenService = new CopyTextFromScreenService();
		private ISnippingScreenshot _snippingScreenshot = new SnippingScreenshot();
		private IOcrEngine _ocrEngine = new TesseractOcrEngine();
		private IImageProcessingService _imageProcessingService = new ResizeImageProcessingService();
		private ISetScreenshotLocation _setScreenshotLocation = new SetScreenshotLocation();
		private ICreateBitmapService _createBitmapService = new CreateBitmapService();
		private Dictionary<EnumFeature, IHotKeyRegister> _activeHotkeys = new Dictionary<EnumFeature, IHotKeyRegister>();
		private MainWindow _mainWindow;
		private readonly Action<string> _showLoadError;
		#endregion

		#region PUBLIC PROPERTIES

		public Action CloseAction { get; set; }
		public SpeechSettings Settings { get; set; }
		public Dictionary<EnumFeature, Hotkey> Hotkeys { get { return Settings.Hotkeys; } }
		public BitmapImage Image { get; set; }
		public ObservableCollection<BitmapImage> Images { get; set; }

		#endregion

		#region COMMANDS

		private RelayCommand<object> _settingsButtonCommand;
		private RelayCommand<object> _imageProcessingSettingsButtonCommand;
		private RelayCommand<object> _aboutCommand;
		private RelayCommand<object> _clostCommand;
		public RelayCommand<object> SettingsButtonCommand { get { return _settingsButtonCommand; } }
		public RelayCommand<object> ImageProcessingSettingsButtonCommand { get { return _imageProcessingSettingsButtonCommand; } }
		public RelayCommand<object> AboutCommand { get { return _aboutCommand; } }
		public RelayCommand<object> ClostCommand { get { return _clostCommand; } }

		#endregion

		#region CONSTRUTORS
		public MainWindowViewModel(MainWindow mainWindow, Action<string> showLoadError = null)
		{
			_mainWindow = mainWindow;
			_showLoadError = showLoadError ?? mainWindow.ShowError;
			Images = new ObservableCollection<BitmapImage>();
			string speechSettingsJson = Properties.Settings.Default.SpeechSettings;
			Settings = LoadSpeechSettings(speechSettingsJson, _showLoadError);
			_speechSettings = Settings;

			_speechManager = SpeechManagerFactory.CreateSpeechManager(_speechSettings);

			AddSupportedHotkeys(_speechSettings);
			RegisterAllHotkeys();

			_settingsButtonCommand = new RelayCommand<object>(SettingsButtonCommandMethod);
			_imageProcessingSettingsButtonCommand = new RelayCommand<object>(ImageProcessingSettingsButtonCommandMethod);
			_aboutCommand = new RelayCommand<object>(AboutCommandMethod);
			_clostCommand = new RelayCommand<object>(CloseCommandMethod);
		}

		#endregion

		#region PUBLIC METHODS

		/// <summary>
		/// Loads the persisted speech settings, falling back to defaults when
		/// the payload cannot be read. Load failures are surfaced to the user.
		/// </summary>
		internal static SpeechSettings LoadSpeechSettings(string json, Action<string> showLoadError)
		{
			SettingsLoadResult<SpeechSettings> loadResult = JsonUtility.LoadSettings(json, SpeechSettings.CreateDefault());
			SpeechSettings settings = loadResult.Value;
			settings.Sanitize();
			if (loadResult.Status == SettingsLoadStatus.Failed)
			{
				showLoadError?.Invoke(
					"Your saved settings could not be loaded and defaults are being used instead." + Environment.NewLine +
					"Saving the settings will replace the stored copy." + Environment.NewLine +
					"Details: " + loadResult.Error?.Message);
				return settings;
			}

			if (loadResult.RequiresMigration)
			{
				PersistMigratedSpeechSettings(settings);
			}
			return settings;
		}

		private static void PersistMigratedSpeechSettings(SpeechSettings settings)
		{
			try
			{
				Properties.Settings.Default.SpeechSettings = JsonSerializer.Serialize(settings, SettingsJson.Options);
				Properties.Settings.Default.Save();
				Trace.TraceInformation("Migrated stored speech settings to schema version {0}.", SettingsJson.CurrentSchemaVersion);
			}
			catch (Exception ex)
			{
				Trace.TraceError("Could not persist migrated speech settings: {0}", ex.Message);
			}
		}

		public void SpeakHotKeyMethod(object sender, EventArgs e)
		{
			try
			{
				string text = _copyTextFromScreenService.GetTextFromScreen();
				_speechManager.SpeakText(TextProcessing.ProcessTextForSpeech(text));
			}
			catch (Exception)
			{
			}
		}
		
		public void InstantScreenshotHotkeyMethod(object sender, EventArgs e)
		{
			try
			{
				if (_speechManager.IsSpeaking)
				{
					_speechManager.StopSpeaking();
					return;
				}

				Bitmap snippingResult = _snippingScreenshot.TakeSnippingScreenshot();

				if (snippingResult == null)
					return;

				//Images.Add(BitmapConverter.ToBitmapImage(snippingResult));

				Bitmap processed = _imageProcessingService.ProcessImage(snippingResult);
				//List<Bitmap> imageProcessing;
				//imageProcessing.ForEach(f => Images.Add(BitmapConverter.ToBitmapImage(f)));
				//OnPropertyChanged(nameof(Image));
				//string orcResult = _ocrEngine.RunOcr(processed);

				//Temp add Grayscale
				var grayScale = new ImageProcessingStage()
				{
					ImageProcessingService = ImageProcessingServiceFactory.CreateService(EnumImageProcessingStages.GrayScale),
					ImageProcessingConfig = ImageProcessingConfigFactory.CreateConfig(EnumImageProcessingStages.GrayScale),
				};
				Bitmap processed2 = grayScale.ImageProcessingService.ProcessImage(processed);

				try
				{
					string orcResult = _ocrEngine.RunOcr(processed2);
					_speechManager.SpeakText(TextProcessing.ProcessTextForSpeech(orcResult));
				}
				finally
				{
					processed2.Dispose();
					processed.Dispose();
					snippingResult.Dispose();
				}
			}
			catch (Exception)
			{
			}
		}

		public void SetScreenshotLocationHotkeyMethod(object sender, EventArgs e)
		{
			try
			{
				_setScreenshotLocation.SetScreenshotLocation();
			}
			catch (Exception)
			{
			}
		}

		public void ReadScreenshotHotkeyMethod(object sender, EventArgs e)
		{
			try
			{
				string screenshotLocationJson = Properties.Settings.Default.ScreenshotSettings;
				SettingsLoadResult<ObjectPositionAndSize> loadResult = JsonUtility.LoadSettings<ObjectPositionAndSize>(screenshotLocationJson, null);
				ObjectPositionAndSize screenshotLocation = loadResult.Value;
				if (loadResult.Status == SettingsLoadStatus.Failed)
				{
					Trace.TraceError("Screenshot location settings could not be loaded: {0}", loadResult.Error?.Message);
				}
				if (screenshotLocation != null
					&& screenshotLocation.Width > 0
					&& screenshotLocation.Height > 0)
				{
					Bitmap image = _createBitmapService.CreateBitmap(screenshotLocation.ToRectangle());
					string orcResult = _ocrEngine.RunOcr(image);
					_speechManager.SpeakText(TextProcessing.ProcessTextForSpeech(orcResult));
					image.Dispose();
				}
			}
			catch (Exception)
			{
			}
		}

		public void SettingsButtonCommandMethod(object _)
		{
			try
			{
				SettingsView settingsView = new SettingsView(Settings);
				settingsView.ShowDialog();
				if (settingsView.SpeechSettings == null)
				{
					return;
				}
				Settings = settingsView.SpeechSettings;

				UnregisterHotkeys();
				_speechManager.SetAllSettings(Settings);
				RegisterAllHotkeys();
				OnPropertyChanged(nameof(Settings));
			}
			catch (Exception)
			{
			}
		}

		public void ImageProcessingSettingsButtonCommandMethod(object _)
		{
			ImageProcessingSettingsView imageProcessingSettingsView = new ImageProcessingSettingsView(_speechSettings);
			imageProcessingSettingsView.ShowDialog();
		}

		public void AboutCommandMethod(object nothing)
		{
			new AboutView().ShowDialog();
		}

		public void CloseCommandMethod(object nothing)
		{
			CloseAction();
		}

		#endregion

		#region PRIVATE METHODS

		private void AddSupportedHotkeys(SpeechSettings settings)
		{
			CheckAndAddHotKey(settings, EnumFeature.Speak, new Hotkey(Keys.NumPad9, Modifiers.Control));
			CheckAndAddHotKey(settings, EnumFeature.InstantScreenshot, new Hotkey(Keys.NumPad8, Modifiers.Control));
			CheckAndAddHotKey(settings, EnumFeature.SetScreenshotLocation, new Hotkey(Keys.NumPad5, Modifiers.Control));
			CheckAndAddHotKey(settings, EnumFeature.SpeakScreenshot, new Hotkey(Keys.NumPad6, Modifiers.Control));
		}

		private void CheckAndAddHotKey(SpeechSettings settings, EnumFeature feature, Hotkey hotkey)
		{
			if (!settings.Hotkeys.ContainsKey(feature))
			{
				settings.Hotkeys.Add(feature, hotkey);
			}
		}

		private void RegisterAllHotkeys()
		{
			RegisterHotkey(EnumFeature.Speak, SpeakHotKeyMethod);
			RegisterHotkey(EnumFeature.InstantScreenshot, InstantScreenshotHotkeyMethod);
			RegisterHotkey(EnumFeature.SetScreenshotLocation, SetScreenshotLocationHotkeyMethod);
			RegisterHotkey(EnumFeature.SpeakScreenshot, ReadScreenshotHotkeyMethod);
		}

		private void RegisterHotkey(EnumFeature feature, EventHandler eventHandler)
		{
			Hotkey hotkey = Settings.Hotkeys[feature];
			IHotKeyRegister hotkeyRegister = new HotKeyRegister(_mainWindow, hotkey);
			hotkeyRegister.HotkeyTriggered += eventHandler;
			_activeHotkeys[feature] = hotkeyRegister;
		}

		private void UnregisterHotkeys()
		{
			UnregisterHotkey(EnumFeature.Speak, SpeakHotKeyMethod);
			UnregisterHotkey(EnumFeature.InstantScreenshot, InstantScreenshotHotkeyMethod);
			UnregisterHotkey(EnumFeature.SetScreenshotLocation, SetScreenshotLocationHotkeyMethod);
			UnregisterHotkey(EnumFeature.SpeakScreenshot, ReadScreenshotHotkeyMethod);
		}

		private void UnregisterHotkey(EnumFeature feature, EventHandler eventHandler)
		{
			if (!_activeHotkeys.TryGetValue(feature, out IHotKeyRegister hotkeyRegister))
			{
				return;
			}
			hotkeyRegister.UnregisterHotkey();
			hotkeyRegister.HotkeyTriggered -= eventHandler;
			_activeHotkeys.Remove(feature);
		}

		#endregion

		public event PropertyChangedEventHandler PropertyChanged;
		protected virtual void OnPropertyChanged(string propertyName = null)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}

	}
}
