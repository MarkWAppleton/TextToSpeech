using OpenCvSharp.Extensions;
using OpenCvSharp;
using System.Drawing;
using TextToSpeech.Services.Interfaces;
using TextToSpeech.Model.ImagePrcessing;

namespace TextToSpeech.Services.ImagePrcessingStages
{
	public class ThresholdingImageProcessingService : IImageProcessingService
	{
		public Bitmap ProcessImage(Bitmap original, IImageProcessingConfig? config = null)
		{
			try
			{
				ThresholdingImageProcessingConfig innerConfig = config as ThresholdingImageProcessingConfig;
				if (innerConfig is null)
				{
					innerConfig = new ThresholdingImageProcessingConfig();
				}

				// Convert System.Drawing.Bitmap to OpenCvSharp's Mat
				using Mat originalMat = original.ToMat();

				// Cv2.Threshold only accepts single-channel images and
				// screenshots arrive as BGRA, so convert to grayscale first.
				using Mat grayMat = new Mat();
				if (originalMat.Channels() == 1)
				{
					originalMat.CopyTo(grayMat);
				}
				else
				{
					ColorConversionCodes toGray = originalMat.Channels() == 3
						? ColorConversionCodes.BGR2GRAY
						: ColorConversionCodes.BGRA2GRAY;
					Cv2.CvtColor(originalMat, grayMat, toGray);
				}

				/*
				 * Adjusting the thresholding parameters and choosing the appropriate thresholding method can help enhance the visibility of text in the image.
				 * You might need to experiment with different thresholding methods and parameters to achieve the best results for your specific images.
				 */

				using Mat thresholdedMat = new Mat();
				Cv2.Threshold(grayMat, thresholdedMat, thresh: innerConfig.Thresh, maxval: innerConfig.Maxval, type: innerConfig.Type);

				// Convert the Mat back to Bitmap
				return thresholdedMat.ToBitmap();
			}
			catch
			{
				//TODO log
				return original;
			}
		}
	}
}
