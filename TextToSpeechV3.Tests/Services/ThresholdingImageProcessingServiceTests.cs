using System;
using System.Drawing;
using System.Drawing.Imaging;
using OpenCvSharp;
using TextToSpeech.Model.ImagePrcessing;
using TextToSpeech.Services.ImagePrcessingStages;
using Xunit;

namespace TextToSpeech.Tests.Services
{
	/// <summary>
	/// Tests for ThresholdingImageProcessingService, using a synthetic
	/// constant-gray image so the threshold outcome is deterministic (no Otsu,
	/// which computes its own threshold and is undefined on constant input).
	///
	/// Regression guard for two defects: the service used to hardcode
	/// thresh/maxval/type and ignore the config entirely, and it fed the
	/// screenshot's BGRA data straight into Cv2.Threshold, which only accepts
	/// single-channel images - so it always threw and silently returned the
	/// original bitmap.
	/// </summary>
	public class ThresholdingImageProcessingServiceTests
	{
		private const int Size = 10;

		private static Bitmap CreateConstantGrayImage(byte grayValue)
		{
			Bitmap bitmap = new Bitmap(Size, Size, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.Clear(Color.FromArgb(255, grayValue, grayValue, grayValue));
			}
			return bitmap;
		}

		private static ThresholdingImageProcessingConfig CreateConfig(ThresholdTypes type)
		{
			return new ThresholdingImageProcessingConfig()
			{
				Thresh = 50,
				Maxval = 255,
				Type = type,
			};
		}

		[Theory]
		[InlineData(ThresholdTypes.Binary, 255)]
		[InlineData(ThresholdTypes.BinaryInv, 0)]
		[InlineData(ThresholdTypes.Trunc, 50)]
		public void ProcessImage_AppliesConfiguredTypeAndThresh(ThresholdTypes type, int expectedGrayValue)
		{
			ThresholdingImageProcessingService service = new ThresholdingImageProcessingService();
			using (Bitmap source = CreateConstantGrayImage(100))
			{
				Bitmap result = service.ProcessImage(source, CreateConfig(type));

				Assert.NotSame(source, result);
				Assert.Equal(expectedGrayValue, result.GetPixel(0, 0).R);
				result.Dispose();
			}
		}

		[Fact]
		public void ProcessImage_WithoutConfig_DoesNotThrowAndReturnsImage()
		{
			ThresholdingImageProcessingService service = new ThresholdingImageProcessingService();
			using (Bitmap source = CreateConstantGrayImage(100))
			{
				Bitmap result = service.ProcessImage(source);

				Assert.NotNull(result);
				Assert.Equal(Size, result.Width);
				result.Dispose();
			}
		}

		[Fact]
		public void ProcessImage_WithNonThresholdConfig_FallsBackToDefaults()
		{
			ThresholdingImageProcessingService service = new ThresholdingImageProcessingService();
			using (Bitmap source = CreateConstantGrayImage(100))
			using (Bitmap result = service.ProcessImage(source, new ResizeImageProcessingConfig()))
			{
				// Default config is Binary | Otsu, which binarises the image,
				// so the result can only be black or white.
				int gray = result.GetPixel(0, 0).R;
				Assert.True(gray == 0 || gray == 255);
			}
		}
	}
}
