using TextToSpeech.Model;
using TextToSpeech.Utility;
using Xunit;

namespace TextToSpeech.Tests.Utility
{
	/// <summary>
	/// Crash fix: TryDeserialize used to return true with a null result for
	/// the literal "null" JSON saved when the user escaped the snip, which
	/// caused a NullReferenceException in ReadScreenshotHotkeyMethod.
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
	}
}
