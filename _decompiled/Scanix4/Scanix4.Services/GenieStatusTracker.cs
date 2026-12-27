using System;

namespace Scanix4.Services;

/// <summary>
/// Whether Genie is currently believed to be active, from the same debounced reading
/// <see cref="Scanix4.Services.TaskCategories.GenieTasks"/> already uses to drive the
/// macro-toggle callbacks. Exists so <see cref="Scanix4.Services.ActionCategories.GenieActions.OnStartGenie"/>
/// can skip clicking the Genie button when it is already on - the button toggles rather than
/// only starting, so a redundant "start" (e.g. a job-wide remote command re-sent to fix one
/// character) was turning it back off on every other character that already had it running.
/// </summary>
public static class GenieStatusTracker
{
	public static bool IsActive { get; private set; }

	/// <summary>
	/// False until the Genie status scan has actually produced a reading. Anything gating its
	/// own behaviour on <see cref="IsActive"/> must check this first: on a setup where the Genie
	/// icon region was never drawn, the scan never runs and IsActive simply stays false forever,
	/// which would otherwise read as a confident "Genie is off" and silently disable that gate's
	/// feature.
	/// </summary>
	public static bool HasReading { get; private set; }

	/// <summary>Runs only while Genie is believed to be OFF; measures how long it has been off.</summary>
	private static readonly System.Diagnostics.Stopwatch _sinceDeactivated = new System.Diagnostics.Stopwatch();

	/// <summary>
	/// How long since Genie was last seen active, or null when it is active right now or has not
	/// been seen active at all this session. Exists so a caller can tell a settled "Genie is off"
	/// apart from one that has only just appeared - the status scan reports a stop on a single
	/// missed reading by design, so a one-frame occlusion of the icon looks exactly like a real
	/// stop until it has held for a moment.
	///
	/// A Stopwatch rather than a DateTime, so changing the PC clock cannot move the deadline.
	/// </summary>
	public static TimeSpan? TimeSinceDeactivated => _sinceDeactivated.IsRunning ? _sinceDeactivated.Elapsed : (TimeSpan?)null;

	public static void SetActive(bool isActive)
	{
		if (isActive)
		{
			// Stopped, not reset-and-running: a stopped stopwatch is how TimeSinceDeactivated
			// reports "no stop to wait out".
			_sinceDeactivated.Reset();
		}
		else if (IsActive)
		{
			// Restart only on the active -> inactive edge. Restarting on every "still off" reading
			// would push the clock forward a few seconds at a time, so the off state would never
			// age and would always look like it had only just happened.
			//
			// The very first reading is deliberately NOT treated as an edge: with the timer left
			// stopped, TimeSinceDeactivated reads null and a caller takes that as "no reason to
			// hold back", which is right at launch - Genie is simply off and should be started.
			_sinceDeactivated.Restart();
		}
		IsActive = isActive;
		HasReading = true;
	}
}
