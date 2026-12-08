using System;
using System.Text.RegularExpressions;
using TextToSpeech.Utility;
using Xunit;

namespace TextToSpeech.Tests.Utility
{
	/// <summary>
	/// Crash fix: Regex.Unescape threw ArgumentException on OCR text
	/// containing stray backslashes (e.g. "C:\Users\...").
	/// </summary>
	public class TextProcessingTests
	{
		[Theory]
		[InlineData("C:\\Users\\test\\file.txt")]
		[InlineData("\\")]
		[InlineData("trailing backslash \\")]
		[InlineData("\\n \\t invalid escapes")]
		public void ProcessTextForSpeech_BackslashesDoNotThrow(string text)
		{
			string result = TextProcessing.ProcessTextForSpeech(text);

			Assert.Equal(text, result);
		}

		[Theory]
		[InlineData("C:\\Users\\test\\file.txt")]
		[InlineData("\\U")]
		public void OldImplementation_RegexUnescape_ThrewOnSameInput(string text)
		{
			// RegexParseException derives from ArgumentException.
			// Only invalid escapes throw; "\n"/"\t" style text unescaped fine.
			Assert.ThrowsAny<ArgumentException>(() => Regex.Unescape(text));
		}

		[Fact]
		public void ProcessTextForSpeech_CollapsesNewlinesToSpaces()
		{
			string result = TextProcessing.ProcessTextForSpeech("a\r\nb\nc\rd");

			Assert.Equal("a b c d", result);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		public void ProcessTextForSpeech_NullOrEmptyReturnsEmpty(string text)
		{
			Assert.Equal(string.Empty, TextProcessing.ProcessTextForSpeech(text));
		}
	}
}
