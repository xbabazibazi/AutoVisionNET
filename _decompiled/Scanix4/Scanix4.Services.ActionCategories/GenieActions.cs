using System;
using System.Drawing;
using InputManager;
using Scanix4.Services;
using Scanix4.Services.BaseClasses;
using SettingsManager;
using SimpleLogger;

namespace Scanix4.Services.ActionCategories;

public class GenieActions(Alarm alarm, Logger logger, InputUtils inputUtils) : BaseActions(inputUtils, logger)
{
	private readonly Alarm _alarm = alarm;

	private new readonly InputUtils _inputUtils = inputUtils;

	private readonly Logger _logger = logger ?? throw new ArgumentNullException("logger");

	private string? _nextTaskId;

	public string? GetNextTaskId()
	{
		return _nextTaskId;
	}

	public void ResetNextTaskId()
	{
		_nextTaskId = null;
	}

	public void OnStartGenie(Point coordinates)
	{
		// The in-game button toggles rather than only starting Genie, so clicking it while it is
		// already on turns it back off. A redundant "start" command (e.g. a job-wide remote
		// command re-sent to fix one character) used to switch off every other character that
		// already had Genie running.
		if (GenieStatusTracker.IsActive)
		{
			_logger.LogDebug("OnStartGenie: Genie zaten aktif, tıklama atlanıyor.");
			return;
		}

		// No reading at all is NOT the same as "Genie is off". The status scan drops into passive
		// mode when its region was never drawn or its template file is missing, and IsActive then
		// stays false forever. Clicking on that basis once a second thrashed Genie on and off
		// endlessly, because the button toggles. Refusing to click outright is not the answer
		// either: it silently kills the workflows that depend on this step - the IceResist-after-TP
		// chain starts the macro through here, so a blind refusal means the macro never starts.
		// So: click while blind, but no more than once per interval. The warning points at the
		// real fix, which is to assign a status template that matches this client.
		if (!GenieStatusTracker.HasReading)
		{
			if (_clickTimer.IsRunning && _clickTimer.Elapsed < BlindClickInterval)
			{
				return;
			}
			WarnStatusUnreadableOnce();
			_clickTimer.Restart();
			MoveAndLeftClick(coordinates);
			return;
		}

		// A single missed reading is enough for GenieTasks to report "off" - deliberately, because
		// a delayed stop leaves the attack macro swinging at nothing. The cost is that one frame
		// of the status icon being covered also reads as "off", and acting on that frame would
		// click the button and switch a perfectly healthy Genie OFF. Requiring the off state to
		// have held for a moment costs nothing real (Genie takes a minute to come up anyway) and
		// removes that whole class of accident.
		TimeSpan? offFor = GenieStatusTracker.TimeSinceDeactivated;
		if (offFor.HasValue && offFor.Value < MinOffBeforeClick)
		{
			_logger.LogDebug($"OnStartGenie: tıklama atlandı, Genie yalnızca {offFor.Value.TotalSeconds:F1} sn önce kapalı okundu (tek karelik yanlış okuma olabilir).");
			return;
		}

		// Genie does not come up the moment it is clicked - it takes StartupSeconds, and during
		// that whole opening the status icon is not up yet, so every scan reads a plain "Genie is
		// off", indistinguishable from one that was never started. Since the button TOGGLES, a
		// second click in that window does not retry the start, it CANCELS it. Ungated, the
		// IceResist chain comes round every ~2.3s and does exactly that, over and over, so Genie
		// never finishes opening at all.
		//
		// Hence the wait is measured from OUR CLICK, which is what starts the opening - not from
		// when Genie stopped. Anchoring it to the stop looks equivalent and is not: the chain
		// would sit out the window before even clicking and only then start the minute-long
		// opening, doubling the downtime.
		//
		// This is also the "did it open yet?" check, in its cheapest form: the GenieStatus scan is
		// already polling continuously, and the IsActive guard above short-circuits the retry the
		// instant it reports success. Nothing extra to poll here - just do not interrupt.
		TimeSpan retryAfter = RetryAfter;
		if (retryAfter > TimeSpan.Zero && _clickTimer.IsRunning && _clickTimer.Elapsed < retryAfter)
		{
			_logger.LogDebug($"OnStartGenie: tıklama atlandı, {_clickTimer.Elapsed.TotalSeconds:F0} sn önce tıklandı ve Genie'nin açılması {retryAfter.TotalSeconds:F0} sn sürüyor - şimdi tıklamak açılışı iptal ederdi.");
			return;
		}

		// LogInformation, not Debug: this is the line that answers "the chain ran / I sent the
		// remote command, so why is Genie still off?" - the single-shot SnapNetStartGenie workflow
		// in particular clicks once and ends, with nothing else to show for it. One line per
		// click, not the ~25 a minute the ungated version used to produce.
		_logger.LogInformation((retryAfter > TimeSpan.Zero)
			? $"Genie başlatma tıklaması gönderildi. Açılması ~{Startup.TotalSeconds:F0} sn sürer; açılmazsa {retryAfter.TotalSeconds:F0} sn sonra tekrar denenecek."
			: "Genie başlatma tıklaması gönderildi.");
		_clickTimer.Restart();
		MoveAndLeftClick(coordinates);
	}

	/// <summary>
	/// How long to wait between clicks taken without a status reading. Deliberately long: every
	/// such click is a coin flip that may switch Genie off, so it has to be rare enough to be
	/// recoverable while still letting the start-Genie workflows make progress.
	/// </summary>
	private static readonly TimeSpan BlindClickInterval = TimeSpan.FromSeconds(15.0);

	/// <summary>
	/// How long "Genie is off" has to have held before it is acted on, so a single covered frame
	/// of the status icon cannot trigger a click that switches a running Genie off.
	/// </summary>
	private static readonly TimeSpan MinOffBeforeClick = TimeSpan.FromSeconds(2.0);

	/// <summary>
	/// Slack added on top of <see cref="Startup"/> before retrying, to cover the delay between
	/// Genie actually coming up and the scan saying so: GenieStatus polls every 3s while it is not
	/// matching and then wants a second consecutive match to confirm. Retrying at exactly
	/// StartupSeconds could therefore land a cancelling click in the gap between "Genie is up" and
	/// "we know Genie is up".
	/// </summary>
	private static readonly TimeSpan StatusConfirmMargin = TimeSpan.FromSeconds(5.0);

	/// <summary>
	/// How long Genie takes to open, from settings. Read per call rather than cached so a change
	/// in the panel takes effect without a restart - the settings layer caches the value itself,
	/// so this is not a database hit.
	/// </summary>
	private static TimeSpan Startup
	{
		get
		{
			int seconds = Settings.Instance.ScreenCapture.StartGenie.StartupSeconds;
			return (seconds > 0) ? TimeSpan.FromSeconds(seconds) : TimeSpan.Zero;
		}
	}

	/// <summary>Earliest a click may be repeated: the opening time plus the detection margin.</summary>
	private static TimeSpan RetryAfter
	{
		get
		{
			TimeSpan startup = Startup;
			return (startup > TimeSpan.Zero) ? startup + StatusConfirmMargin : TimeSpan.Zero;
		}
	}

	/// <summary>Measures the gap between start clicks. A Stopwatch, so changing the PC clock cannot affect it.</summary>
	private readonly System.Diagnostics.Stopwatch _clickTimer = new System.Diagnostics.Stopwatch();

	private bool _warnedStatusUnreadable;

	/// <summary>Said once a session: at one click per second this would otherwise flood the log.</summary>
	private void WarnStatusUnreadableOnce()
	{
		if (_warnedStatusUnreadable)
		{
			return;
		}
		_warnedStatusUnreadable = true;
		_logger.LogWarning("Genie durumu okunamadığı için Genie başlatma tıklaması yapılmıyor. Şablonlar bölümünden \"Genie Durumu\" görselini bu bilgisayarda yeniden atayın ve arama bölgesinin çizili olduğundan emin olun.");
	}
}
