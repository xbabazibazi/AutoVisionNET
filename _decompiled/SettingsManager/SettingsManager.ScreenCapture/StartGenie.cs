using System;
using EVOX.Data;

namespace SettingsManager.ScreenCapture;

public class StartGenie : ScreenCaptureSettingsBase
{
	protected override string[] Keys => new string[2] { "IsActive", "StartupSeconds" };

	public bool IsActive
	{
		get
		{
			return GetSetting<bool>("IsActive");
		}
		set
		{
			SetSetting("IsActive", value);
		}
	}

	/// <summary>
	/// How long Genie takes to actually come up after its button is clicked. Not a cooldown or a
	/// lock-out - nothing stops the button being clicked again; the click simply starts a process
	/// that takes this long to finish.
	///
	/// Which is the whole problem, because the button TOGGLES: a second click during the opening
	/// cancels it. And the opening is invisible - the status icon is not up yet, so every scan
	/// during it reads a plain "Genie is off", exactly like a Genie that was never started. Left
	/// to itself the IceResist chain reads that as "off, click it" and re-clicks every ~2.3
	/// seconds, so the one thing it must never do is the only thing it does: Genie is started and
	/// cancelled over and over and never actually opens.
	///
	/// So after a click the retry waits this long (plus a small margin for the status scan to
	/// report, see GenieActions) before trying again - which is the "did it open yet?" polling in
	/// its cheapest form, since the GenieStatus scan is already watching continuously and
	/// IsActive short-circuits the retry the moment it comes up.
	///
	/// A setting rather than a constant because it is a server rule that can change without this
	/// code changing - and because nothing on screen will ever correct a wrong number here, the
	/// operator has to be able to.
	/// </summary>
	public int StartupSeconds
	{
		get
		{
			return GetSetting<int>("StartupSeconds");
		}
		set
		{
			SetSetting("StartupSeconds", value);
		}
	}

	public StartGenie(DbManager dbManager)
		: base(dbManager, "StartGenie")
	{
	}

	protected override object GetDefaultValue(string key)
	{
		if (1 == 0)
		{
		}
		if (key == "IsActive")
		{
			bool flag = false;
			if (1 == 0)
			{
			}
			return flag;
		}
		if (key == "StartupSeconds")
		{
			return 60;
		}
		throw new ArgumentException("Unknown setting: " + key);
	}
}
