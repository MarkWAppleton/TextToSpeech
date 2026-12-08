using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Media.Ocr;

namespace TextToSpeech.Utility
{
	public static class TextProcessing
	{
		public static string ProcessTextForSpeech(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return string.Empty;
			}
			return text
				.Replace("\r\n", " ")
				.Replace("\r", " ")
				.Replace("\n", " ");
		}
	}
}
