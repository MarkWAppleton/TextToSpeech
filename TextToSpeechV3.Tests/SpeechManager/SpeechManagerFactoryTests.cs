using TextToSpeech.Model;
using TextToSpeech.SpeechManager;
using Xunit;

namespace TextToSpeech.Tests.SpeechManager
{
	/// <summary>
	/// An unrecognised engine falls back to the legacy manager, never null.
	/// </summary>
	public class SpeechManagerFactoryTests
	{
		[Fact]
		public void CreateSpeechManager_UnknownEnum_ReturnsLegacyFallback()
		{
			ISpeechManager manager = SpeechManagerFactory.CreateSpeechManager((EnumSpeechEngine)999);

			Assert.NotNull(manager);
			Assert.Equal(EnumSpeechEngine.Legacy, manager.EngineType);
		}

		[Fact]
		public void CreateSpeechManager_UnknownEngineInSettings_ReturnsManager()
		{
			SpeechSettings settings = new SpeechSettings()
			{
				Engine = (EnumSpeechEngine)999,
				Voice = "",
				Rate = 1.6,
				Volume = 1,
			};

			ISpeechManager manager = SpeechManagerFactory.CreateSpeechManager(settings);

			Assert.NotNull(manager);
		}

		[Fact]
		public void CreateSpeechManager_Legacy_ReturnsSapi()
		{
			ISpeechManager manager = SpeechManagerFactory.CreateSpeechManager(EnumSpeechEngine.Legacy);

			Assert.NotNull(manager);
			Assert.Equal(EnumSpeechEngine.Legacy, manager.EngineType);
		}

		[Fact]
		public void CreateSpeechManager_Windows10_ReturnsWindowsMedia()
		{
			ISpeechManager manager = SpeechManagerFactory.CreateSpeechManager(EnumSpeechEngine.Windows10);

			Assert.NotNull(manager);
			Assert.Equal(EnumSpeechEngine.Windows10, manager.EngineType);
		}
	}
}
