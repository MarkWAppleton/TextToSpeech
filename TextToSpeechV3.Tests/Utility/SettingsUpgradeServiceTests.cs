using System;
using TextToSpeech.Utility;
using Xunit;

namespace TextToSpeech.Tests.Utility
{
	public class SettingsUpgradeServiceTests
	{
		private sealed class RecordingCalls
		{
			public int UpgradeCalls;
			public int MarkCalls;
			public int SaveCalls;
		}

		private static SettingsUpgradeService CreateService(bool needsUpgrade, RecordingCalls calls, Action upgrade = null)
		{
			return new SettingsUpgradeService(
				() => needsUpgrade,
				() => { calls.UpgradeCalls++; upgrade?.Invoke(); },
				() => calls.MarkCalls++,
				() => calls.SaveCalls++);
		}

		[Fact]
		public void UpgradeIfNeeded_FirstRun_PerformsUpgradeMarksAndSaves()
		{
			RecordingCalls calls = new RecordingCalls();
			SettingsUpgradeService service = CreateService(true, calls);

			service.UpgradeIfNeeded();

			Assert.Equal(1, calls.UpgradeCalls);
			Assert.Equal(1, calls.MarkCalls);
			Assert.Equal(1, calls.SaveCalls);
		}

		[Fact]
		public void UpgradeIfNeeded_AlreadyUpgraded_DoesNothing()
		{
			RecordingCalls calls = new RecordingCalls();
			SettingsUpgradeService service = CreateService(false, calls);

			service.UpgradeIfNeeded();

			Assert.Equal(0, calls.UpgradeCalls);
			Assert.Equal(0, calls.MarkCalls);
			Assert.Equal(0, calls.SaveCalls);
		}

		[Fact]
		public void UpgradeIfNeeded_CalledTwice_OnlyUpgradesOnce()
		{
			RecordingCalls calls = new RecordingCalls();
			bool upgraded = false;
			SettingsUpgradeService service = CreateService(!upgraded, calls, () => upgraded = true);

			service.UpgradeIfNeeded();
			// Second call with the flag now set, as it would be after a restart.
			SettingsUpgradeService secondPass = CreateService(!upgraded, calls);

			secondPass.UpgradeIfNeeded();

			Assert.Equal(1, calls.UpgradeCalls);
		}

		[Fact]
		public void UpgradeIfNeeded_UpgradeThrows_DoesNotThrowAndDoesNotMark()
		{
			RecordingCalls calls = new RecordingCalls();
			SettingsUpgradeService service = CreateService(true, calls, () => throw new InvalidOperationException("corrupt user.config"));

			service.UpgradeIfNeeded();

			Assert.Equal(1, calls.UpgradeCalls);
			Assert.Equal(0, calls.MarkCalls);
			Assert.Equal(0, calls.SaveCalls);
		}

		[Fact]
		public void Constructor_NullDelegates_Throw()
		{
			Assert.Throws<ArgumentNullException>(() => new SettingsUpgradeService(null, () => { }, () => { }, () => { }));
			Assert.Throws<ArgumentNullException>(() => new SettingsUpgradeService(() => true, null, () => { }, () => { }));
			Assert.Throws<ArgumentNullException>(() => new SettingsUpgradeService(() => true, () => { }, null, () => { }));
			Assert.Throws<ArgumentNullException>(() => new SettingsUpgradeService(() => true, () => { }, () => { }, null));
		}
	}
}
