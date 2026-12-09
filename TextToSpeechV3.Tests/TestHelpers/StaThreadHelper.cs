using System;
using System.Threading;
using Xunit;

namespace TextToSpeech.Tests.TestHelpers
{
	/// <summary>
	/// All ViewModel tests live in one collection: the view models touch
	/// process-wide state (Properties.Settings.Default, global hotkey
	/// registration, WPF windows), so they must never run in parallel.
	/// </summary>
	[CollectionDefinition("ViewModelTests", DisableParallelization = true)]
	public class ViewModelTestsCollection
	{
	}

	/// <summary>
	/// WPF windows and dependency objects can only be created on an STA
	/// thread, and the xUnit worker threads are MTA. This helper runs each
	/// test body on a dedicated STA thread and rethrows any failure on the
	/// calling thread. The thread (and everything created on it) dies with
	/// the test.
	/// </summary>
	public static class StaThreadHelper
	{
		public static void Run(Action testAction)
		{
			Exception caughtException = null;
			Thread thread = new Thread(() =>
			{
				try
				{
					testAction();
				}
				catch (Exception ex)
				{
					caughtException = ex;
				}
			});
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
			thread.Join();
			if (caughtException != null)
			{
				throw caughtException;
			}
		}
	}
}
