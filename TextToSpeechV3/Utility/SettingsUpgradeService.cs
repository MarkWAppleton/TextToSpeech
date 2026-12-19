using System;
using System.Diagnostics;

namespace TextToSpeech.Utility
{
	/// <summary>
	/// Runs <c>Settings.Default.Upgrade()</c> exactly once per user profile,
	/// guarded by a persisted flag. Failures are logged, never thrown.
	/// </summary>
	public class SettingsUpgradeService
	{
		private readonly Func<bool> _upgradeNeeded;
		private readonly Action _performUpgrade;
		private readonly Action _markUpgraded;
		private readonly Action _save;

		public SettingsUpgradeService(Func<bool> upgradeNeeded, Action performUpgrade, Action markUpgraded, Action save)
		{
			_upgradeNeeded = upgradeNeeded ?? throw new ArgumentNullException(nameof(upgradeNeeded));
			_performUpgrade = performUpgrade ?? throw new ArgumentNullException(nameof(performUpgrade));
			_markUpgraded = markUpgraded ?? throw new ArgumentNullException(nameof(markUpgraded));
			_save = save ?? throw new ArgumentNullException(nameof(save));
		}

		public static SettingsUpgradeService CreateDefault()
		{
			return new SettingsUpgradeService(
				() => !Properties.Settings.Default.SettingsUpgradePerformed,
				() => Properties.Settings.Default.Upgrade(),
				() => Properties.Settings.Default.SettingsUpgradePerformed = true,
				() => Properties.Settings.Default.Save());
		}

		/// <summary>
		/// Performs the upgrade the first time only. Failures are logged and
		/// the flag is left unset so the upgrade is retried next run.
		/// </summary>
		public void UpgradeIfNeeded()
		{
			try
			{
				if (!_upgradeNeeded())
				{
					return;
				}

				_performUpgrade();
				_markUpgraded();
				_save();
			}
			catch (Exception ex)
			{
				Trace.TraceError("Settings upgrade failed: {0}", ex.Message);
			}
		}
	}
}
