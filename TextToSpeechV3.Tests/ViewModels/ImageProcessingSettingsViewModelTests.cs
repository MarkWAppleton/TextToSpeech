using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using TextToSpeech.Model;
using TextToSpeech.Model.ImagePrcessing;
using TextToSpeech.Services.ImagePrcessingStages;
using TextToSpeech.SpeechManager;
using TextToSpeech.Utility;
using TextToSpeech.ViewModels;
using Xunit;

namespace TextToSpeech.Tests.ViewModels
{
	/// <summary>
	/// Tests for ImageProcessingSettingsViewModel. The view parameter is only
	/// stored, so the tests pass null and never construct the real window.
	///
	/// Not covered:
	/// - TakeScreenshotButtonCommandMethod: opens the snipping dialog.
	/// - ReadScreenshotCommandMethod: runs OCR and speaks the result.
	/// </summary>
	[Collection("ViewModelTests")]
	public class ImageProcessingSettingsViewModelTests
	{
		private static ImageProcessingSettingsViewModel CreateViewModel()
		{
			SpeechSettings speechSettings = new SpeechSettings()
			{
				Voice = "",
				Rate = 1.6,
				Volume = 1,
				Engine = EnumSpeechEngine.Legacy,
			};
			return new ImageProcessingSettingsViewModel(null, speechSettings);
		}

		[Fact]
		public void Constructor_AddsDefaultResizeStage()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();

			Assert.Single(viewModel.ImageProcessingPipeline);
			ImageProcessingStage stage = viewModel.ImageProcessingPipeline[0];
			Assert.IsType<ResizeImageProcessingService>(stage.ImageProcessingService);
			Assert.IsType<ResizeImageProcessingConfig>(stage.ImageProcessingConfig);
		}

		[Fact]
		public void Constructor_ExposesAllCommands()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();

			Assert.NotNull(viewModel.TakeScreenshotButtonCommand);
			Assert.NotNull(viewModel.RunPipelineButtonCommand);
			Assert.NotNull(viewModel.ReadScreenshotCommand);
			Assert.NotNull(viewModel.AddStageToImageProcessingPipeline);
			Assert.NotNull(viewModel.DeleteStageFromImageProcessingPipeline);
			Assert.NotNull(viewModel.MoveUpStageInImageProcessingPipeline);
			Assert.NotNull(viewModel.MoveDownStageInImageProcessingPipeline);
		}

		[Fact]
		public void AddStageToImageProcessingPipelineMethod_AppendsStageWithServiceAndConfig()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();
			List<string> notified = new List<string>();
			viewModel.PropertyChanged += (sender, args) => notified.Add(args.PropertyName);

			viewModel.AddStageToImageProcessingPipelineMethod(EnumImageProcessingStages.GrayScale);

			Assert.Equal(2, viewModel.ImageProcessingPipeline.Count);
			ImageProcessingStage stage = viewModel.ImageProcessingPipeline[1];
			Assert.IsType<GrayScaleImageProcessingService>(stage.ImageProcessingService);
			Assert.IsType<GrayScaleImageProcessingConfig>(stage.ImageProcessingConfig);
			Assert.Contains(nameof(ImageProcessingSettingsViewModel.ImageProcessingPipeline), notified);
		}

		[Fact]
		public void DeleteStageFromImageProcessingPipelineDeleteMethod_RemovesStage()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();
			ImageProcessingStage toDelete = viewModel.ImageProcessingPipeline[0];

			viewModel.DeleteStageFromImageProcessingPipelineDeleteMethod(toDelete);

			Assert.Empty(viewModel.ImageProcessingPipeline);
		}

		[Fact]
		public void MoveUpStageInImageProcessingPipelineMethod_MovesStageTowardsStart()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();
			viewModel.AddStageToImageProcessingPipelineMethod(EnumImageProcessingStages.GrayScale);
			viewModel.AddStageToImageProcessingPipelineMethod(EnumImageProcessingStages.GaussianBlur);
			ImageProcessingStage grayScale = viewModel.ImageProcessingPipeline[1];

			viewModel.MoveUpStageInImageProcessingPipelineMethod(grayScale);

			Assert.IsType<GrayScaleImageProcessingService>(viewModel.ImageProcessingPipeline[0].ImageProcessingService);
			Assert.IsType<ResizeImageProcessingService>(viewModel.ImageProcessingPipeline[1].ImageProcessingService);
			Assert.IsType<GaussianBlurImageProcessingService>(viewModel.ImageProcessingPipeline[2].ImageProcessingService);
		}

		[Fact]
		public void MoveDownStageInImageProcessingPipelineMethod_MovesStageTowardsEnd()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();
			viewModel.AddStageToImageProcessingPipelineMethod(EnumImageProcessingStages.GrayScale);
			viewModel.AddStageToImageProcessingPipelineMethod(EnumImageProcessingStages.GaussianBlur);
			ImageProcessingStage resize = viewModel.ImageProcessingPipeline[0];

			viewModel.MoveDownStageInImageProcessingPipelineMethod(resize);

			Assert.IsType<GrayScaleImageProcessingService>(viewModel.ImageProcessingPipeline[0].ImageProcessingService);
			Assert.IsType<ResizeImageProcessingService>(viewModel.ImageProcessingPipeline[1].ImageProcessingService);
			Assert.IsType<GaussianBlurImageProcessingService>(viewModel.ImageProcessingPipeline[2].ImageProcessingService);
		}

		/// <summary>
		/// Crash-fix guard: moving the last stage down must be a silent no-op,
		/// not an ArgumentOutOfRangeException from inserting past the end of
		/// the list.
		/// </summary>
		[Fact]
		public void MoveDownStageInImageProcessingPipelineMethod_OnLastStage_IsNoOp()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();
			ImageProcessingStage resize = viewModel.ImageProcessingPipeline[0];

			viewModel.MoveDownStageInImageProcessingPipelineMethod(resize);

			Assert.Single(viewModel.ImageProcessingPipeline);
			Assert.Same(resize, viewModel.ImageProcessingPipeline[0]);
		}

		/// <summary>
		/// Crash-fix guard: moving the first stage up must be a silent no-op,
		/// not an ArgumentOutOfRangeException from inserting at index -1.
		/// </summary>
		[Fact]
		public void MoveUpStageInImageProcessingPipelineMethod_OnFirstStage_IsNoOp()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();
			ImageProcessingStage resize = viewModel.ImageProcessingPipeline[0];

			viewModel.MoveUpStageInImageProcessingPipelineMethod(resize);

			Assert.Single(viewModel.ImageProcessingPipeline);
			Assert.Same(resize, viewModel.ImageProcessingPipeline[0]);
		}

		[Fact]
		public void ImageProcessingStages_ListsEverySupportedStage()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();

			Assert.Equal(5, viewModel.ImageProcessingStages.Count);
			Assert.Equal(EnumImageProcessingStages.Resize, viewModel.ImageProcessingStages[0]);
			Assert.Equal(EnumImageProcessingStages.GrayScale, viewModel.ImageProcessingStages[1]);
			Assert.Equal(EnumImageProcessingStages.GaussianBlur, viewModel.ImageProcessingStages[2]);
			Assert.Equal(EnumImageProcessingStages.MedianBlur, viewModel.ImageProcessingStages[3]);
			Assert.Equal(EnumImageProcessingStages.Threshholding, viewModel.ImageProcessingStages[4]);
		}

		[Fact]
		public void RunPipelineButtonCommandMethod_WithoutImage_DoesNothing()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();

			Exception exception = Record.Exception(() => viewModel.RunPipelineButtonCommandMethod(null));

			Assert.Null(exception);
			Assert.Empty(viewModel.ImageBitmapList);
		}

		/// <summary>
		/// The pipeline run seeds the preview list with the source image and
		/// then appends one image per stage. ImageBitmap is normally filled by
		/// the snipping dialog, so the test injects it via the private field.
		/// </summary>
		[Fact]
		public void RunPipelineButtonCommandMethod_WithImage_ProcessesEveryStage()
		{
			ImageProcessingSettingsViewModel viewModel = CreateViewModel();
			using (Bitmap source = new Bitmap(10, 10))
			{
				FieldInfo imageBitmapField = typeof(ImageProcessingSettingsViewModel)
					.GetField("_imageBitmap", BindingFlags.NonPublic | BindingFlags.Instance);
				imageBitmapField.SetValue(viewModel, source);

				viewModel.RunPipelineButtonCommandMethod(null);

				Assert.Equal(2, viewModel.ImageBitmapList.Count);
				Assert.Equal(10, viewModel.ImageBitmapList[0].Width);
				Assert.Equal(20, viewModel.ImageBitmapList[1].Width);
			}
		}
	}
}
