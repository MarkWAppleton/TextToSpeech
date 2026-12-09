using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TextToSpeech.Model.ImagePrcessing
{
	public class ThresholdingImageProcessingConfig : IImageProcessingConfig
	{
		public double Thresh { get; set; } = 0;
		public double Maxval { get; set; } = 255;
		public ThresholdTypes Type { get; set; } = ThresholdTypes.Binary | ThresholdTypes.Otsu;

		/// <summary>
		/// One option per ThresholdTypes flag, built from the initial Type so
		/// the checkboxes reflect the defaults. Ticking any option recombines
		/// Type from the current selection.
		/// </summary>
		public IReadOnlyList<ThresholdTypeOption> TypeOptions { get; }

		public ThresholdingImageProcessingConfig()
		{
			TypeOptions = Enum.GetValues(typeof(ThresholdTypes)).Cast<ThresholdTypes>()
				.Select(flag => new ThresholdTypeOption(flag, Type.HasFlag(flag), SyncTypeFromOptions))
				.ToList();
		}

		private void SyncTypeFromOptions(ThresholdTypeOption _)
		{
			ThresholdTypes combined = 0;
			foreach (ThresholdTypeOption option in TypeOptions)
			{
				if (option.IsSelected)
				{
					combined |= option.Flag;
				}
			}
			Type = combined;
		}
	}
}
