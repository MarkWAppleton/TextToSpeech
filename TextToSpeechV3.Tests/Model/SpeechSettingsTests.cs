using System;
using System.Collections.Generic;
using TextToSpeech.Hotkeys;
using TextToSpeech.Model;
using TextToSpeech.SpeechManager;
using TextToSpeech.Utility;
using Xunit;

namespace TextToSpeech.Tests.Model
{
	/// <summary>
	/// Tests for the load-time sanitising of SpeechSettings.
	/// </summary>
	public class SpeechSettingsTests
	{
		[Fact]
		public void CreateDefault_UsesKnownDefaultsAndCurrentSchemaVersion()
		{
			SpeechSettings settings = SpeechSettings.CreateDefault();

			Assert.Equal(SettingsJson.CurrentSchemaVersion, settings.SchemaVersion);
			Assert.Equal(SpeechSettings.DefaultRate, settings.Rate);
			Assert.Equal(SpeechSettings.DefaultVolume, settings.Volume);
			Assert.Equal(EnumSpeechEngine.Legacy, settings.Engine);
			Assert.Empty(settings.Hotkeys);
		}

		[Theory]
		[InlineData(999, 2)]
		[InlineData(-5, 0)]
		[InlineData(3.3, 2)]
		[InlineData(1.6, 1.6)]
		public void Sanitize_ClampsRateIntoValidDomain(double loaded, double expected)
		{
			SpeechSettings settings = new SpeechSettings() { Rate = loaded };

			settings.Sanitize();

			Assert.Equal(expected, settings.Rate);
		}

		[Theory]
		[InlineData(999, 1)]
		[InlineData(-1, 0)]
		[InlineData(0.5, 0.5)]
		public void Sanitize_ClampsVolumeIntoValidDomain(double loaded, double expected)
		{
			SpeechSettings settings = new SpeechSettings() { Volume = loaded };

			settings.Sanitize();

			Assert.Equal(expected, settings.Volume);
		}

		[Fact]
		public void Sanitize_NonFiniteNumbers_FallBackToDefaults()
		{
			SpeechSettings settings = new SpeechSettings()
			{
				Rate = double.NaN,
				Volume = double.PositiveInfinity,
			};

			settings.Sanitize();

			Assert.Equal(SpeechSettings.DefaultRate, settings.Rate);
			Assert.Equal(SpeechSettings.DefaultVolume, settings.Volume);
		}

		[Fact]
		public void Sanitize_UndefinedEngine_FallsBackToLegacy()
		{
			SpeechSettings settings = new SpeechSettings() { Engine = (EnumSpeechEngine)42 };

			settings.Sanitize();

			Assert.Equal(EnumSpeechEngine.Legacy, settings.Engine);
		}

		[Fact]
		public void Sanitize_NullHotkeysDictionary_ReplacedWithEmptyDictionary()
		{
			SpeechSettings settings = new SpeechSettings() { Hotkeys = null };

			settings.Sanitize();

			Assert.NotNull(settings.Hotkeys);
			Assert.Empty(settings.Hotkeys);
		}

		[Fact]
		public void Sanitize_UndefinedFeatureKey_Removed()
		{
			SpeechSettings settings = new SpeechSettings();
			settings.Hotkeys[(EnumFeature)99] = new Hotkey(Keys.NumPad9, Modifiers.Control);
			settings.SetHotkey(EnumFeature.Speak, new Hotkey(Keys.NumPad8, Modifiers.Control));

			settings.Sanitize();

			Assert.Single(settings.Hotkeys);
			Assert.True(settings.Hotkeys.ContainsKey(EnumFeature.Speak));
		}

		[Fact]
		public void Sanitize_NullHotkeyEntry_Removed()
		{
			// A payload like {"Hotkeys":{"Speak":null}} deserialises cleanly;
			// a null Hotkey must not survive.
			SpeechSettings settings = new SpeechSettings();
			settings.Hotkeys[EnumFeature.Speak] = null;
			settings.SetHotkey(EnumFeature.SpeakScreenshot, new Hotkey(Keys.NumPad6, Modifiers.Control));

			settings.Sanitize();

			Assert.Single(settings.Hotkeys);
			Assert.True(settings.Hotkeys.ContainsKey(EnumFeature.SpeakScreenshot));
		}
	}
}
