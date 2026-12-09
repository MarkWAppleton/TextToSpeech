using System;
using System.Collections.Generic;
using System.Linq;
using OpenCvSharp;
using TextToSpeech.Model.ImagePrcessing;
using Xunit;

namespace TextToSpeech.Tests.Model.ImagePrcessing
{
	/// <summary>
	/// Tests for the flag-enum editor backing the thresholding stage: one
	/// ThresholdTypeOption per ThresholdTypes value, mirrored from the config's
	/// Type on construction, with changes written back to Type.
	///
	/// Note on the data: ThresholdTypes.Binary equals 0, so HasFlag(Binary) is
	/// always true and clearing it cannot change Type. The tests work with
	/// non-zero flags (Otsu, Triangle, BinaryInv) for the toggle behaviour.
	/// </summary>
	public class ThresholdingImageProcessingConfigTests
	{
		private static List<ThresholdTypes> SelectedFlags(ThresholdingImageProcessingConfig config)
		{
			return config.TypeOptions
				.Where(option => option.IsSelected)
				.Select(option => option.Flag)
				.ToList();
		}

		[Fact]
		public void Constructor_TypeOptions_ContainsEveryThresholdTypesValue()
		{
			ThresholdingImageProcessingConfig config = new ThresholdingImageProcessingConfig();

			List<ThresholdTypes> expected = Enum.GetValues(typeof(ThresholdTypes)).Cast<ThresholdTypes>().ToList();

			Assert.Equal(expected.Count, config.TypeOptions.Count);
			Assert.Equal(
				expected.OrderBy(flag => (int)flag).ToList(),
				config.TypeOptions.Select(option => option.Flag).OrderBy(flag => (int)flag).ToList());
		}

		[Fact]
		public void Constructor_TypeOptions_MirrorTheDefaultType()
		{
			ThresholdingImageProcessingConfig config = new ThresholdingImageProcessingConfig();
			ThresholdTypes defaultType = config.Type;

			foreach (ThresholdTypeOption option in config.TypeOptions)
			{
				Assert.Equal(defaultType.HasFlag(option.Flag), option.IsSelected);
			}

			Assert.Contains(ThresholdTypes.Binary, SelectedFlags(config));
			Assert.Contains(ThresholdTypes.Otsu, SelectedFlags(config));
			Assert.DoesNotContain(ThresholdTypes.Triangle, SelectedFlags(config));
		}

		[Fact]
		public void Option_Name_IsTheFlagName()
		{
			ThresholdingImageProcessingConfig config = new ThresholdingImageProcessingConfig();
			ThresholdTypeOption option = config.TypeOptions.Single(o => o.Flag == ThresholdTypes.Otsu);

			Assert.Equal(nameof(ThresholdTypes.Otsu), option.Name);
		}

		[Fact]
		public void IsSelected_TogglingOneOption_RecombinesType()
		{
			ThresholdingImageProcessingConfig config = new ThresholdingImageProcessingConfig();
			ThresholdTypeOption otsu = config.TypeOptions.Single(o => o.Flag == ThresholdTypes.Otsu);

			otsu.IsSelected = false;

			Assert.Equal(ThresholdTypes.Binary, config.Type);

			otsu.IsSelected = true;

			Assert.Equal(ThresholdTypes.Binary | ThresholdTypes.Otsu, config.Type);
		}

		[Fact]
		public void IsSelected_TogglingMultipleOptions_RecombinesType()
		{
			ThresholdingImageProcessingConfig config = new ThresholdingImageProcessingConfig();
			ThresholdTypeOption binaryInv = config.TypeOptions.Single(o => o.Flag == ThresholdTypes.BinaryInv);
			ThresholdTypeOption triangle = config.TypeOptions.Single(o => o.Flag == ThresholdTypes.Triangle);
			ThresholdTypeOption otsu = config.TypeOptions.Single(o => o.Flag == ThresholdTypes.Otsu);

			binaryInv.IsSelected = true;
			triangle.IsSelected = true;
			otsu.IsSelected = false;

			Assert.Equal(ThresholdTypes.BinaryInv | ThresholdTypes.Triangle, config.Type);
		}

		[Fact]
		public void IsSelected_SettingSameValue_DoesNotChangeAnything()
		{
			ThresholdingImageProcessingConfig config = new ThresholdingImageProcessingConfig();
			ThresholdTypeOption otsu = config.TypeOptions.Single(o => o.Flag == ThresholdTypes.Otsu);
			List<string> notified = new List<string>();
			otsu.PropertyChanged += (sender, args) => notified.Add(args.PropertyName);

			otsu.IsSelected = true;

			Assert.Equal(ThresholdTypes.Binary | ThresholdTypes.Otsu, config.Type);
			Assert.Empty(notified);
		}

		[Fact]
		public void IsSelected_Change_RaisesPropertyChangedAndWritesBackToType()
		{
			ThresholdingImageProcessingConfig config = new ThresholdingImageProcessingConfig();
			ThresholdTypeOption triangle = config.TypeOptions.Single(o => o.Flag == ThresholdTypes.Triangle);
			List<string> notified = new List<string>();
			triangle.PropertyChanged += (sender, args) => notified.Add(args.PropertyName);

			triangle.IsSelected = true;

			Assert.Contains(nameof(ThresholdTypeOption.IsSelected), notified);
			Assert.Contains(ThresholdTypes.Triangle, SelectedFlags(config));
		}

		[Fact]
		public void IsSelected_Change_InvokesCallbackWithTheOption()
		{
			ThresholdTypeOption invokedWith = null;
			ThresholdTypeOption option = new ThresholdTypeOption(
				ThresholdTypes.Otsu, false, selected => invokedWith = selected);

			option.IsSelected = true;

			Assert.Same(option, invokedWith);
		}

		[Fact]
		public void IsSelected_SettingSameValue_DoesNotInvokeCallback()
		{
			bool callbackInvoked = false;
			ThresholdTypeOption option = new ThresholdTypeOption(
				ThresholdTypes.Otsu, false, selected => callbackInvoked = true);

			option.IsSelected = false;

			Assert.False(callbackInvoked);
		}
	}
}
