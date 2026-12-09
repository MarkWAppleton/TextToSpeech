using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using TextToSpeech.Services;
using TextToSpeech.Services.ImagePrcessingStages;
using TextToSpeech.Services.Interfaces;
using Xunit;
using Xunit.Abstractions;

namespace TextToSpeech.Tests.Services
{
	/// <summary>
	/// Stress test for the screenshot capture -> resize -> grayscale -> OCR
	/// pipeline, mirroring MainWindowViewModel.ReadScreenshotHotkeyMethod and
	/// InstantScreenshotHotkeyMethod. The loop deliberately does NOT dispose
	/// the intermediate bitmaps, so it measures the worst case: even when a
	/// caller forgets disposal, everything here must be reclaimed by the GC
	/// and finalizers rather than leaking.
	///
	/// Private bytes are sampled after a forced full GC at checkpoints and
	/// asserted on the tail-half slope; GDI handle counts are reported for
	/// information, since GDI exhaustion (10k per process) is the practical
	/// failure mode of undisposed bitmaps long before managed memory shows it.
	/// </summary>
	[Collection("ViewModelTests")]
	public class ImagePipelineLeakTests
	{
		private const int Iterations = 150;
		private const int CheckpointEvery = 25;
		private static readonly Rectangle CaptureRegion = new Rectangle(0, 0, 400, 300);

		private readonly ITestOutputHelper _output;

		public ImagePipelineLeakTests(ITestOutputHelper output)
		{
			_output = output;
		}

		[DllImport("user32.dll")]
		private static extern uint GetGuiResources(IntPtr hProcess, uint uiFlags);

		private const uint GdiObjects = 0;

		private static void ForceFullGc()
		{
			for (int i = 0; i < 3; i++)
			{
				GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
				GC.WaitForPendingFinalizers();
			}
		}

		private static void RunPipelineOnce(
			ICreateBitmapService capture,
			IImageProcessingService resize,
			IImageProcessingService grayScale,
			IOcrEngine ocr)
		{
			Bitmap image = capture.CreateBitmap(CaptureRegion);
			Bitmap resized = resize.ProcessImage(image);
			Bitmap processed = grayScale.ProcessImage(resized);
			ocr.RunOcr(processed);
		}

		/// <summary>
		/// Least-squares slope in bytes per iteration across the checkpoints.
		/// </summary>
		private static double SlopePerIteration(List<(int Iteration, long PrivateBytes)> points)
		{
			double n = points.Count;
			double sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;

			foreach ((int iteration, long privateBytes) in points)
			{
				sumX += iteration;
				sumY += privateBytes;
				sumXY += iteration * privateBytes;
				sumX2 += iteration * iteration;
			}

			return (n * sumXY - sumX * sumY) / (n * sumX2 - sumX * sumX);
		}

		[Fact]
		public void RepeatedCaptureProcessOcr_PrivateBytesDoNotClimb()
		{
			ICreateBitmapService capture = new CreateBitmapService();
			IImageProcessingService resize = new ResizeImageProcessingService();
			IImageProcessingService grayScale = new GrayScaleImageProcessingService();
			IOcrEngine ocr = new TesseractOcrEngine();

			// Warm up one-time initialisation (Tesseract data load, OpenCV DLLs).
			RunPipelineOnce(capture, resize, grayScale, ocr);
			ForceFullGc();

			Process currentProcess = Process.GetCurrentProcess();
			List<(int Iteration, long PrivateBytes)> points = new List<(int, long)>();
			points.Add((0, currentProcess.PrivateMemorySize64));
			uint gdiStart = GetGuiResources(currentProcess.Handle, GdiObjects);

			for (int i = 1; i <= Iterations; i++)
			{
				RunPipelineOnce(capture, resize, grayScale, ocr);

				if (i % CheckpointEvery == 0)
				{
					uint gdiBeforeGc = GetGuiResources(currentProcess.Handle, GdiObjects);
					ForceFullGc();
					uint gdiAfterGc = GetGuiResources(currentProcess.Handle, GdiObjects);
					points.Add((i, currentProcess.PrivateMemorySize64));
					_output.WriteLine(
						$"iteration {i}: privateBytes {currentProcess.PrivateMemorySize64 / 1048576.0:F2} MB, " +
						$"GDI before GC {gdiBeforeGc}, after GC {gdiAfterGc}");
				}
			}

			List<(int Iteration, long PrivateBytes)> tail =
				points.GetRange(points.Count / 2, points.Count - points.Count / 2);
			double tailBytesPerIteration = SlopePerIteration(tail);
			uint gdiEnd = GetGuiResources(currentProcess.Handle, GdiObjects);

			_output.WriteLine($"Overall slope: {SlopePerIteration(points):F0} bytes per iteration");
			_output.WriteLine($"Tail-half slope: {tailBytesPerIteration:F0} bytes per iteration");
			_output.WriteLine($"GDI objects: start {gdiStart}, end (after GC) {gdiEnd}");

			// 2 KB per iteration is generous; a real leak costs far more.
			Assert.True(tailBytesPerIteration < 2048,
				$"Private memory grows by {tailBytesPerIteration:F0} bytes per capture+process+OCR iteration (tail half) - suspected leak");
		}
	}
}
