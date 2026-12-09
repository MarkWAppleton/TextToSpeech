using System;
using System.Windows;
using System.Windows.Input;
using TextToSpeech.Model;
using TextToSpeech.Tests.TestHelpers;
using TextToSpeech.ViewModels;
using TextToSpeech.Views;
using Xunit;

namespace TextToSpeech.Tests.ViewModels
{
	/// <summary>
	/// Tests for SnippingToolViewModel. Most tests pass a null view because
	/// the view model only touches it in the completion paths; those use a
	/// real (never shown) SnippingTool window.
	///
	/// Not covered: MouseUpCommandMethod — it translates the selection
	/// rectangle through the live visual tree (PointToScreen), which needs a
	/// rendered, on-screen window.
	/// </summary>
	[Collection("ViewModelTests")]
	public class SnippingToolViewModelTests
	{
		[Fact]
		public void Constructor_InitialisesHiddenSnippingState()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);

				Assert.Equal(Visibility.Hidden, viewModel.RectabgleVisibility);
				Assert.Equal(0, viewModel.SnippingWindow.XCoordinate);
				Assert.Equal(0, viewModel.SnippingWindow.YCoordinate);
				Assert.Equal(0, viewModel.SnippingWindow.Width);
				Assert.Equal(0, viewModel.SnippingWindow.Height);
			});
		}

		[Fact]
		public void MouseDownCommandMethod_StartsSnipAtMousePosition()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);

				viewModel.MouseDownCommandMethod(new Point(120, 80));

				Assert.Equal(Visibility.Visible, viewModel.RectabgleVisibility);
				Assert.Equal(120, viewModel.SnippingWindow.XCoordinate);
				Assert.Equal(80, viewModel.SnippingWindow.YCoordinate);
				Assert.Equal(0, viewModel.SnippingWindow.Width);
				Assert.Equal(0, viewModel.SnippingWindow.Height);
			});
		}

		[Fact]
		public void MouseDownCommandMethod_SecondMouseDownIsIgnored()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);
				viewModel.MouseDownCommandMethod(new Point(120, 80));

				viewModel.MouseDownCommandMethod(new Point(300, 300));

				Assert.Equal(120, viewModel.SnippingWindow.XCoordinate);
				Assert.Equal(80, viewModel.SnippingWindow.YCoordinate);
			});
		}

		[Fact]
		public void MouseMoveCommandMethod_WhileSnipping_GrowsRectangle()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);
				viewModel.MouseDownCommandMethod(new Point(100, 100));

				viewModel.MouseMoveCommandMethod(new Point(180, 160));

				Assert.Equal(100, viewModel.SnippingWindow.XCoordinate);
				Assert.Equal(100, viewModel.SnippingWindow.YCoordinate);
				Assert.Equal(80, viewModel.SnippingWindow.Width);
				Assert.Equal(60, viewModel.SnippingWindow.Height);
			});
		}

		/// <summary>
		/// Only top-left to bottom-right drags are supported; a drag past the
		/// start position clamps the size at zero instead of going negative.
		/// </summary>
		[Fact]
		public void MouseMoveCommandMethod_DragBeforeStart_ClampsSizeToZero()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);
				viewModel.MouseDownCommandMethod(new Point(100, 100));

				viewModel.MouseMoveCommandMethod(new Point(50, 80));

				Assert.Equal(0, viewModel.SnippingWindow.Width);
				Assert.Equal(0, viewModel.SnippingWindow.Height);
			});
		}

		[Fact]
		public void MouseMoveCommandMethod_NotSnipping_DoesNothing()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);

				viewModel.MouseMoveCommandMethod(new Point(180, 160));

				Assert.Equal(0, viewModel.SnippingWindow.Width);
				Assert.Equal(0, viewModel.SnippingWindow.Height);
			});
		}

		/// <summary>
		/// Escape while dragging cancels the current snip: the overlay hides,
		/// the selection resets, and the window stays open.
		/// </summary>
		[Fact]
		public void KeyUpMethod_EscapeDuringSnip_CancelsSnipAndStaysOpen()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);
				viewModel.MouseDownCommandMethod(new Point(100, 100));
				viewModel.MouseMoveCommandMethod(new Point(180, 160));
				bool closed = false;
				viewModel.CloseAction = () => closed = true;

				viewModel.KeyUpMethod(Key.Escape);

				Assert.Equal(Visibility.Hidden, viewModel.RectabgleVisibility);
				Assert.Equal(0, viewModel.SnippingWindow.XCoordinate);
				Assert.Equal(0, viewModel.SnippingWindow.Width);
				Assert.False(closed);
			});
		}

		/// <summary>
		/// Crash-fix guard: Escape outside a snip ends the tool with a null
		/// result, which SetScreenshotLocation treats as "keep the saved
		/// region".
		/// </summary>
		[Fact]
		public void KeyUpMethod_EscapeWithoutSnip_SetsNullResultAndCloses()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewTestHarness harness = new SnippingToolViewTestHarness();
				SnippingToolViewModel viewModel = harness.CreateViewModel();
				bool closed = false;
				viewModel.CloseAction = () => closed = true;

				viewModel.KeyUpMethod(Key.Escape);

				Assert.Null(harness.View.Result);
				Assert.True(closed);
			});
		}

		[Fact]
		public void KeyUpMethod_OtherKey_IsIgnored()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);
				bool closed = false;
				viewModel.CloseAction = () => closed = true;

				viewModel.KeyUpMethod(Key.A);

				Assert.False(closed);
			});
		}

		/// <summary>
		/// MouseDownButtonMethod is the right-click handler: it shows the
		/// overlay again and stops the active drag, so later mouse moves no
		/// longer change the selection.
		/// </summary>
		[Fact]
		public void MouseDownButtonMethod_StopsActiveDrag()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);
				viewModel.MouseDownCommandMethod(new Point(100, 100));
				viewModel.MouseMoveCommandMethod(new Point(180, 160));

				viewModel.MouseDownButtonMethod(MouseButton.Right);
				viewModel.MouseMoveCommandMethod(new Point(200, 200));

				Assert.Equal(Visibility.Visible, viewModel.RectabgleVisibility);
				Assert.Equal(80, viewModel.SnippingWindow.Width);
				Assert.Equal(60, viewModel.SnippingWindow.Height);
			});
		}

		/// <summary>
		/// Creates a real SnippingTool window (never shown) for the paths that
		/// write the result back to the view.
		/// </summary>
		private class SnippingToolViewTestHarness
		{
			public SnippingTool View { get; private set; }

			public SnippingToolViewModel CreateViewModel()
			{
				View = new SnippingTool();
				return Assert.IsType<SnippingToolViewModel>(View.DataContext);
			}
		}

		[Fact]
		public void MouseUpCommandMethod_RequiresSnip()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewTestHarness harness = new SnippingToolViewTestHarness();
				SnippingToolViewModel viewModel = harness.CreateViewModel();
				bool closed = false;
				viewModel.CloseAction = () => closed = true;

				// Mouse up without a prior mouse down: nothing happens.
				Exception exception = Record.Exception(() => viewModel.MouseUpCommandMethod(null));
				Assert.Null(exception);
				Assert.False(closed);
			});
		}

		[Fact]
		public void Constructor_SetsScreenPositionAcrossMonitors()
		{
			StaThreadHelper.Run(() =>
			{
				SnippingToolViewModel viewModel = new SnippingToolViewModel(null);

				// The overlay must start at or before the primary working
				// area origin (negative values are valid for secondary
				// monitors placed left/above).
				Assert.True(viewModel.ScreenPosition.X <= SystemParameters.WorkArea.Left + double.Epsilon
					|| viewModel.ScreenPosition.X < 0);
			});
		}
	}
}
