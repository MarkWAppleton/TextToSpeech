using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SpeechLib;
using TextToSpeech.Model;

namespace TextToSpeech.SpeechManager
{
	public class SAPI : ISpeechManager
	{
		private SpVoice _spVoice;
		private bool _isSpeaking;

		public EnumSpeechEngine EngineType => EnumSpeechEngine.Legacy;
		public bool IsSpeaking => _isSpeaking;

		public SAPI()
		{
			_spVoice = new SpVoice();
			_spVoice.EndStream += SPVoiceEndSpeaking;
			_spVoice.AlertBoundary = SpeechVoiceEvents.SVEPhoneme;
			_isSpeaking = false;
		}

		public IEnumerable<string> GetVoices()
		{
			List<string> results = new List<string>();
			ISpeechObjectTokens voices = new SpVoice().GetVoices();

			for(int i = 0; i < voices.Count; i++)
			{
				SpObjectToken voice = voices.Item(i);
				string name = voice.GetDescription();
				results.Add(name);
			}

			return results;
		}

		public Task SpeakText(string text)
		{
			if (_isSpeaking)
			{
				StopSpeaking();
			}
			else
			{
				_isSpeaking = true;
				int queueID = _spVoice.Speak(text, SpeechVoiceSpeakFlags.SVSFlagsAsync | SpeechVoiceSpeakFlags.SVSFPurgeBeforeSpeak);
			}
			return Task.CompletedTask;
		}
		public void StopSpeaking()
		{
			if (_isSpeaking)
			{
				_spVoice.Speak("", SpeechVoiceSpeakFlags.SVSFPurgeBeforeSpeak);
				_isSpeaking = false;
			}
		}

		public void SetVoice(string name)
		{
			ISpeechObjectTokens voices = new SpVoice().GetVoices();

			if (voices.Count == 0)
			{
				return;
			}

			for (int i = 0; i < voices.Count; i++)
			{
				SpObjectToken voice = voices.Item(i);
				if (string.Equals(voice.GetDescription(), name))
				{
					_spVoice.Voice = voice;
					return;
				}
			}
			_spVoice.Voice = voices.Item(0);
		}
		public void SetRate(double rate)
		{
			_spVoice.Rate = Math.Clamp(ConvertDoubleToInt(rate), -10, 10);
		}

		public void SetVolume(double volume)
		{
			_spVoice.Volume = Math.Clamp(ConvertDoubleToInt(volume) * 100, 0, 100);
		}

		/// <summary>
		/// Converts 0-2 double to a whole number (1.6 becomes 6)
		/// </summary>
		/// <param name="value"></param>
		/// <returns></returns>
		private int ConvertDoubleToInt(double value)
		{
			if(value >= 2)
			{
				return 2;
			}
			else if(value == 1)
			{
				return 1;
			}
			var decimalPart = value - Math.Truncate(value);
			return (int)(decimalPart * 10);
		}

		private void SPVoiceEndSpeaking(int StreamNumber, object StreamPosition)
		{
			_isSpeaking = false;
		}

		public void SetAllSettings(SpeechSettings settings)
		{
			try
			{
				SetVoice(settings.Voice);
			}
			catch (Exception)
			{
			}
			try
			{
				SetRate(settings.Rate);
			}
			catch (Exception)
			{
			}
			try
			{
				SetVolume(settings.Volume);
			}
			catch (Exception)
			{
			}
		}

	}
}
