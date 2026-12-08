using TextToSpeech.Model;

namespace TextToSpeech.SpeechManager
{
	static class SpeechManagerFactory
	{
		public static ISpeechManager CreateSpeechManager(EnumSpeechEngine speechEngine)
		{
			switch (speechEngine)
			{
				case EnumSpeechEngine.Windows10:
					return new WindowsMediaSpeechSynthesis();
				default:
					return new SAPI();
			}
		}
		public static ISpeechManager CreateSpeechManager(SpeechSettings settings)
		{
			ISpeechManager sm = null;
			switch (settings.Engine)
			{
				case EnumSpeechEngine.Legacy:
					sm = new SAPI();
					break;
				case EnumSpeechEngine.Windows10:
					sm = new WindowsMediaSpeechSynthesis();
					break;
				default:
					sm = new SAPI();
					break;
			}
			sm.SetAllSettings(settings);
			return sm;
		}
	}
}
