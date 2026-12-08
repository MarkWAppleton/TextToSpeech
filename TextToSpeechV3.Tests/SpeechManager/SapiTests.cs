using System;
using TextToSpeech.Model;
using TextToSpeech.SpeechManager;
using Xunit;

namespace TextToSpeech.Tests.SpeechManager
{
	/// <summary>
	/// Crash fix: SetVolume produced 500 for Volume = 1.5 (valid range 0-100)
	/// and SetRate 15 for Rate = 1.5 (valid range -10..10), both throwing
	/// COMException at startup or on saving settings; SetVoice threw when no
	/// voice matched. All are now clamped/guarded and swallow failures.
	/// </summary>
	public class SapiTests
	{
		[Theory]
		[InlineData(1.5)]
		[InlineData(0.3)]
		[InlineData(-2)]
		[InlineData(50)]
		public void SetVolume_OutOfRangeDoesNotThrow(double volume)
		{
			SAPI sapi = new SAPI();

			sapi.SetVolume(volume);
		}

		[Theory]
		[InlineData(1.5)]
		[InlineData(-20)]
		[InlineData(50)]
		public void SetRate_OutOfRangeDoesNotThrow(double rate)
		{
			SAPI sapi = new SAPI();

			sapi.SetRate(rate);
		}

		[Fact]
		public void SetVoice_UnknownNameDoesNotThrow()
		{
			SAPI sapi = new SAPI();

			sapi.SetVoice("Voice That Does Not Exist");
		}

		[Fact]
		public void OldImplementation_Volume500_ThrewComException()
		{
			// Volume = 1.5 with the old ConvertDoubleToInt math produced 5 * 100 = 500.
			object spVoice = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));

			Assert.ThrowsAny<Exception>(() => spVoice.GetType().InvokeMember(
				"Volume",
				System.Reflection.BindingFlags.SetProperty,
				null,
				spVoice,
				new object[] { 500 }));
		}

		[Fact]
		public void SetAllSettings_DoesNotThrow()
		{
			SAPI sapi = new SAPI();
			SpeechSettings settings = new SpeechSettings()
			{
				Engine = (EnumSpeechEngine)999,
				Voice = "",
				Rate = 1.6,
				Volume = 1.5,
			};

			sapi.SetAllSettings(settings);
		}
	}
}
