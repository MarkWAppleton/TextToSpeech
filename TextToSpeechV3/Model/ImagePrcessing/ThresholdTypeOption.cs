using OpenCvSharp;
using System;
using System.ComponentModel;

namespace TextToSpeech.Model.ImagePrcessing
{
	/// <summary>
	/// Wraps a single ThresholdTypes flag so the settings UI can bind one
	/// CheckBox per flag with a plain two-way binding. Ticking a box calls
	/// back into the owning config, which recombines Type from all options.
	/// </summary>
	public class ThresholdTypeOption : INotifyPropertyChanged
	{
		private bool _isSelected;
		private readonly Action<ThresholdTypeOption> _selectionChanged;

		public ThresholdTypes Flag { get; }
		public string Name { get { return Flag.ToString(); } }
		public bool IsSelected
		{
			get
			{
				return _isSelected;
			}
			set
			{
				if (_isSelected == value)
				{
					return;
				}
				_isSelected = value;
				OnPropertyChanged(nameof(IsSelected));
				_selectionChanged?.Invoke(this);
			}
		}

		public ThresholdTypeOption(ThresholdTypes flag, bool isSelected, Action<ThresholdTypeOption> selectionChanged)
		{
			Flag = flag;
			_isSelected = isSelected;
			_selectionChanged = selectionChanged;
		}

		public event PropertyChangedEventHandler PropertyChanged;
		protected virtual void OnPropertyChanged(string propertyName = null)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}
	}
}
