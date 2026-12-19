using System.Text.Json;
using TextToSpeech.Hotkeys;
using TextToSpeech.Model;
using TextToSpeech.SpeechManager;
using TextToSpeech.Utility;
using Xunit;

namespace TextToSpeech.Tests.Utility
{
	/// <summary>
	/// Degenerate payloads (the literal "null", invalid JSON) do not
	/// deserialize to a passing result.
	/// </summary>
	public class JsonUtilityTests
	{
		[Fact]
		public void TryDeserialize_NullLiteral_ReturnsFalse()
		{
			bool ok = JsonUtility.TryDeserialize<ObjectPositionAndSize>("null", out ObjectPositionAndSize result);

			Assert.False(ok);
			Assert.Null(result);
		}

		[Fact]
		public void TryDeserialize_Garbage_ReturnsFalse()
		{
			Assert.False(JsonUtility.TryDeserialize<ObjectPositionAndSize>("{not json", out _));
		}

		[Fact]
		public void TryDeserialize_ValidJson_ReturnsTrueWithValues()
		{
			string json = "{\"Voice\":\"Microsoft David\",\"Rate\":1.6,\"Volume\":1,\"Engine\":0}";

			bool ok = JsonUtility.TryDeserialize<SpeechSettings>(json, out SpeechSettings result);

			Assert.True(ok);
			Assert.NotNull(result);
			Assert.Equal(1.6, result.Rate);
			Assert.Equal("Microsoft David", result.Voice);
		}

		[Fact]
		public void DeserializeOrDefault_Garbage_ReturnsFallback()
		{
			SpeechSettings fallback = new SpeechSettings() { Rate = 1.6 };

			SpeechSettings result = JsonUtility.DeserializeOrDefault("{not json", fallback);

			Assert.Same(fallback, result);
		}

		[Fact]
		public void Serialize_WritesEnumNamesForHotkeyDictionaryKeys()
		{
			SpeechSettings settings = new SpeechSettings()
			{
				SchemaVersion = SettingsJson.CurrentSchemaVersion,
				Engine = EnumSpeechEngine.Legacy,
			};
			settings.SetHotkey(EnumFeature.Speak, new Hotkey(Keys.NumPad9, Modifiers.Control));

			string json = JsonSerializer.Serialize(settings, SettingsJson.Options);

			Assert.Contains("\"Speak\"", json);
			Assert.Contains("\"NumPad9\"", json);
			Assert.Contains("\"Control\"", json);
			Assert.Contains("\"Legacy\"", json);
		}

		[Fact]
		public void RoundTrip_PreservesHotkeysAfterRenumberingSimulation()
		{
			// Serialises by name, so re-ordering or renumbering EnumFeature
			// members cannot remap saved hotkeys onto the wrong feature.
			SpeechSettings settings = new SpeechSettings();
			settings.SetHotkey(EnumFeature.Speak, new Hotkey(Keys.NumPad9, Modifiers.Control));
			settings.SetHotkey(EnumFeature.SpeakScreenshot, new Hotkey(Keys.NumPad6, Modifiers.Control));

			string json = JsonSerializer.Serialize(settings, SettingsJson.Options);
			SpeechSettings restored = JsonSerializer.Deserialize<SpeechSettings>(json, SettingsJson.Options);

			Assert.Equal(Keys.NumPad9, restored.Hotkeys[EnumFeature.Speak].Key);
			Assert.Equal(Modifiers.Control, restored.Hotkeys[EnumFeature.Speak].Modifier);
			Assert.Equal(Keys.NumPad6, restored.Hotkeys[EnumFeature.SpeakScreenshot].Key);
		}

		[Fact]
		public void Deserialize_LegacyNumericPayload_StillLoads()
		{
			// Payload shape written before enum-name serialisation existed:
			// numeric dictionary keys and numeric enum values.
			string legacyJson = "{\"Rate\":1.6,\"Volume\":1,\"Engine\":0,\"Hotkeys\":{\"0\":{\"Key\":83,\"Modifier\":2}}}";

			SpeechSettings result = JsonSerializer.Deserialize<SpeechSettings>(legacyJson, SettingsJson.Options);

			Assert.Equal(EnumSpeechEngine.Legacy, result.Engine);
			Assert.Equal(Keys.NumPad9, result.Hotkeys[EnumFeature.Speak].Key);
			Assert.Equal(Modifiers.Control, result.Hotkeys[EnumFeature.Speak].Modifier);
		}

		#region LoadSettings

		[Fact]
		public void LoadSettings_EmptyJson_ReturnsEmptyWithFallback()
		{
			SpeechSettings fallback = SpeechSettings.CreateDefault();

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings("", fallback);

			Assert.Equal(SettingsLoadStatus.Empty, result.Status);
			Assert.Same(fallback, result.Value);
			Assert.Null(result.Error);
		}

		[Fact]
		public void LoadSettings_WhitespaceJson_ReturnsEmptyWithFallback()
		{
			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings("  \t ", SpeechSettings.CreateDefault());

			Assert.Equal(SettingsLoadStatus.Empty, result.Status);
			Assert.Null(result.Error);
		}

		[Fact]
		public void LoadSettings_Garbage_ReturnsFailedWithFallbackAndError()
		{
			SpeechSettings fallback = SpeechSettings.CreateDefault();

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings("{not json", fallback);

			Assert.Equal(SettingsLoadStatus.Failed, result.Status);
			Assert.Same(fallback, result.Value);
			Assert.NotNull(result.Error);
		}

		[Fact]
		public void LoadSettings_NullLiteral_ReturnsFailed()
		{
			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>("null", SpeechSettings.CreateDefault());

			Assert.Equal(SettingsLoadStatus.Failed, result.Status);
		}

		[Fact]
		public void LoadSettings_UnknownEnumValue_ReturnsFailed()
		{
			// An enum name that no longer exists is a load failure.
			string json = "{\"SchemaVersion\":1,\"Engine\":\"NoSuchEngine\"}";

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>(json, SpeechSettings.CreateDefault());

			Assert.Equal(SettingsLoadStatus.Failed, result.Status);
			Assert.NotNull(result.Error);
		}

		[Fact]
		public void LoadSettings_LegacyPayloadWithoutVersion_LoadsAndStampsCurrentVersion()
		{
			string legacyJson = "{\"Rate\":1.6,\"Volume\":1,\"Engine\":0}";

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>(legacyJson, SpeechSettings.CreateDefault());

			Assert.Equal(SettingsLoadStatus.Loaded, result.Status);
			Assert.Equal(SettingsJson.CurrentSchemaVersion, result.Value.SchemaVersion);
			Assert.Equal(1.6, result.Value.Rate);
		}

		[Fact]
		public void LoadSettings_LegacyPayloadWithoutVersion_RequiresMigration()
		{
			// Version-less payloads predate enum-name serialisation.
			string legacyJson = "{\"Rate\":1.6,\"Volume\":1,\"Engine\":0,\"Hotkeys\":{\"0\":{\"Key\":83,\"Modifier\":2}}}";

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>(legacyJson, SpeechSettings.CreateDefault());

			Assert.Equal(SettingsLoadStatus.Loaded, result.Status);
			Assert.True(result.RequiresMigration);
		}

		[Fact]
		public void LoadSettings_OlderSchemaVersion_RequiresMigration()
		{
			// (Reserved for when the version is bumped above 1.)
			string json = "{\"SchemaVersion\":0,\"Rate\":1.6}";

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>(json, SpeechSettings.CreateDefault());

			Assert.True(result.RequiresMigration);
		}

		[Fact]
		public void LoadSettings_CurrentVersion_DoesNotRequireMigration()
		{
			string json = JsonSerializer.Serialize(SpeechSettings.CreateDefault(), SettingsJson.Options);

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>(json, SpeechSettings.CreateDefault());

			Assert.False(result.RequiresMigration);
		}

		[Fact]
		public void LoadSettings_EmptyOrFailed_DoesNotRequireMigration()
		{
			Assert.False(JsonUtility.LoadSettings<SpeechSettings>("", SpeechSettings.CreateDefault()).RequiresMigration);
			Assert.False(JsonUtility.LoadSettings<SpeechSettings>("{not json", SpeechSettings.CreateDefault()).RequiresMigration);
			Assert.False(JsonUtility.LoadSettings<SpeechSettings>("{\"SchemaVersion\":99}", SpeechSettings.CreateDefault()).RequiresMigration);
		}

		[Fact]
		public void LoadSettings_CurrentVersion_Loads()
		{
			SpeechSettings settings = SpeechSettings.CreateDefault();
			string json = JsonSerializer.Serialize(settings, SettingsJson.Options);

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>(json, SpeechSettings.CreateDefault());

			Assert.Equal(SettingsLoadStatus.Loaded, result.Status);
			Assert.Equal(1.6, result.Value.Rate);
		}

		[Fact]
		public void LoadSettings_NewerSchemaVersion_ReturnsFailed()
		{
			string json = "{\"SchemaVersion\":99,\"Rate\":1.6}";

			SettingsLoadResult<SpeechSettings> result = JsonUtility.LoadSettings<SpeechSettings>(json, SpeechSettings.CreateDefault());

			Assert.Equal(SettingsLoadStatus.Failed, result.Status);
			Assert.NotNull(result.Error);
		}

		[Fact]
		public void LoadSettings_ScreenshotRegion_ValidPayloadLoads()
		{
			ObjectPositionAndSize region = new ObjectPositionAndSize(10, 20, 300, 200);
			string json = JsonSerializer.Serialize(region, SettingsJson.Options);

			SettingsLoadResult<ObjectPositionAndSize> result = JsonUtility.LoadSettings(json, region);

			Assert.Equal(SettingsLoadStatus.Loaded, result.Status);
			Assert.Equal(300, result.Value.Width);
		}

		#endregion
	}
}
