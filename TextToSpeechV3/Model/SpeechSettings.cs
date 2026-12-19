using System;
using System.Collections.Generic;
using System.Linq;
using TextToSpeech.SpeechManager;
using TextToSpeech.Utility;

namespace TextToSpeech.Model
{
	public class SpeechSettings : ISchemaVersioned
	{
		public const double DefaultRate = 1.6;
		public const double DefaultVolume = 1;

		/// <summary>Valid speech rate domain for the speech engines (0 .. 2).</summary>
		public const double MinRate = 0;
		public const double MaxRate = 2;

		/// <summary>Valid volume domain (0 .. 1, scaled by the engine).</summary>
		public const double MinVolume = 0;
		public const double MaxVolume = 1;

		public int SchemaVersion { get; set; }
		public string Voice { get; set; }
		public double Rate { get; set; }
		public double Volume { get; set; }
		public EnumSpeechEngine Engine { get; set; }
		public Dictionary<EnumFeature, Hotkey> Hotkeys { get; set; }

		public SpeechSettings()
		{
			SchemaVersion = SettingsJson.CurrentSchemaVersion;
			Hotkeys = new Dictionary<EnumFeature, Hotkey>();
		}

		public static SpeechSettings CreateDefault()
		{
			return new SpeechSettings()
			{
				SchemaVersion = SettingsJson.CurrentSchemaVersion,
				Rate = DefaultRate,
				Volume = DefaultVolume,
				Voice = "",
				Engine = EnumSpeechEngine.Legacy,
			};
		}

		public void SetHotkey(EnumFeature feature, Hotkey hotkey)
		{
			if (!Hotkeys.ContainsKey(feature))
			{
				Hotkeys.Add(feature, new Hotkey());
			}
			Hotkeys[feature] = hotkey;
		}

		/// <summary>
		/// Clamps values loaded from a hand-edited or corrupt file into the
		/// valid domain.
		/// </summary>
		public void Sanitize()
		{
			Rate = ClampRange(Rate, MinRate, MaxRate, DefaultRate);
			Volume = ClampRange(Volume, MinVolume, MaxVolume, DefaultVolume);

			if (!Enum.IsDefined(typeof(EnumSpeechEngine), Engine))
			{
				Engine = EnumSpeechEngine.Legacy;
			}

			if (Hotkeys == null)
			{
				Hotkeys = new Dictionary<EnumFeature, Hotkey>();
				return;
			}

			List<EnumFeature> undefined = Hotkeys.Keys.Where(k => !Enum.IsDefined(typeof(EnumFeature), k) || Hotkeys[k] == null).ToList();
			foreach (EnumFeature feature in undefined)
			{
				Hotkeys.Remove(feature);
			}
		}

		private static double ClampRange(double value, double min, double max, double fallback)
		{
			if (!double.IsFinite(value))
			{
				return fallback;
			}
			return Math.Clamp(value, min, max);
		}

		public SpeechSettings ShallowClone()
		{
			return (SpeechSettings)this.MemberwiseClone();
		}

		public bool IsValid(out List<string> errors)
		{
			errors = new List<string>();
			var duplicates = Hotkeys.Where(w => Hotkeys.Any(a => a.Key != w.Key && a.Value.Key == w.Value.Key && a.Value.Modifier == w.Value.Modifier));
			if(duplicates.Count() > 0)
			{
				errors.Add("All Hotkeys must be unique.");
				return false;
			}
			return true;
		}
	}
}
