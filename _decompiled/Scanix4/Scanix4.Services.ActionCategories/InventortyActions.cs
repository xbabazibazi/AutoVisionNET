using System;
using InputManager;
using Scanix4.Services.BaseClasses;
using Scanix4;
using SettingsManager;
using SettingsManager.ScreenCapture;
using SimpleLogger;
using SnapNetClient;

namespace Scanix4.Services.ActionCategories;

public class InventortyActions(Alarm alarm, Logger logger, InputUtils inputUtils) : BaseActions(inputUtils, logger)
{
	/// <summary>
	/// How many consecutive zero readings are required before a zero is trusted as "bag full".
	/// A single zero can be a capture glitch or a frame where the inventory was redrawing.
	/// </summary>
	private const int RequiredZeroReadings = 2;

	// A count of 0 is ambiguous: it means "bag completely full" but it is also what the scan
	// returns whenever the inventory window simply isn't open right now - which, in normal bot
	// operation, is most of the time. A zero is only trusted as "full" if the bag was confirmed
	// open (a non-zero reading) recently; once that confirmation goes stale, the bag is assumed
	// closed rather than full, however long ago it was last actually seen full or empty.
	private static readonly TimeSpan MaxGapSinceConfirmedOpen = TimeSpan.FromSeconds(20.0);

	private readonly Alarm _alarm = alarm;

	private new readonly InputUtils _inputUtils = inputUtils;

	private readonly Logger _logger = logger ?? throw new ArgumentNullException("logger");

	private string? _nextTaskId;

	private readonly InventorySlotAlert _settings = Settings.Instance.ScreenCapture.InventorySlotAlert;

	private DateTime? _lastConfirmedOpenUtc;

	// The value of the last non-zero reading, kept alongside its timestamp. Closing the window
	// drops the count straight to 0 from whatever it last was, while a bag that is genuinely
	// filling up counts down gradually as it approaches empty. Requiring the last real reading to
	// already be near the alert threshold catches that difference: 5 -> 3 -> 1 -> 0 is a real
	// fill, but 18 -> [window closes] -> 0 is not - the window was still well short of full a
	// moment ago.
	private int? _lastNonZeroValue;

	private int _consecutiveZeroReadings;

	public string? GetNextTaskId()
	{
		return _nextTaskId;
	}

	public void ResetNextTaskId()
	{
		_nextTaskId = null;
	}

	/// <summary>
	/// Pure decision logic for the inventory alert, split out so it can be exercised directly.
	/// Returns (shouldAlert, looksClosed): looksClosed is true when a 0 reading is being treated
	/// as "the window isn't open" rather than "the bag is full".
	/// </summary>
	public static (bool ShouldAlert, bool LooksClosed) Evaluate(int emptySlot, int lowSlotThreshold, TimeSpan? timeSinceConfirmedOpen, int? lastNonZeroValue, int consecutiveZeroReadings)
	{
		if (emptySlot > 0)
		{
			return (emptySlot <= lowSlotThreshold, false);
		}
		// emptySlot == 0: only trust this as "genuinely full" if the bag was recently confirmed
		// open AND was already close to full the last time it had a real reading. Anything else
		// (never confirmed open, confirmation stale, or last seen well above the threshold) means
		// this 0 is almost certainly "window closed", not "bag full".
		bool trustedAsFull = timeSinceConfirmedOpen.HasValue
			&& timeSinceConfirmedOpen.Value <= MaxGapSinceConfirmedOpen
			&& lastNonZeroValue.HasValue
			&& lastNonZeroValue.Value <= lowSlotThreshold
			&& consecutiveZeroReadings >= RequiredZeroReadings;
		return (trustedAsFull, !trustedAsFull);
	}

	public void OnInventorySlotAlert(int EmptySlot)
	{
		bool suppressed = InventoryScanSuppressor.IsSuppressed;

		// A repair dialog (or anything else that covers the inventory region) makes this reading
		// meaningless - it counts the dialog, not the bag. Drop it entirely without touching the
		// streak state, so a covered screen can neither raise an alarm nor corrupt the zero run.
		if (suppressed)
		{
			InventorySlotMonitor.Report(EmptySlot, suppressed: true, looksClosed: false);
			return;
		}

		DateTime now = DateTime.UtcNow;
		if (EmptySlot > 0)
		{
			_lastConfirmedOpenUtc = now;
			_lastNonZeroValue = EmptySlot;
			_consecutiveZeroReadings = 0;
		}
		else
		{
			_consecutiveZeroReadings++;
		}

		TimeSpan? timeSinceConfirmedOpen = _lastConfirmedOpenUtc.HasValue ? now - _lastConfirmedOpenUtc.Value : null;
		(bool shouldAlert, bool looksClosed) = Evaluate(EmptySlot, _settings.LowSlotThreshold, timeSinceConfirmedOpen, _lastNonZeroValue, _consecutiveZeroReadings);

		// Publish every reading so the UI can show what the scanner currently sees and the
		// threshold can be set against real numbers instead of guesswork.
		InventorySlotMonitor.Report(EmptySlot, suppressed: false, looksClosed);

		// Repairing by hand drags the inventory window somewhere else, so the slot count read
		// from the configured region during a repair describes whatever now sits there, not the
		// bag - and that is what kept setting the alarm off mid-repair. Genie running stands in
		// for "actually farming, so this reading means something". Only applied once the Genie
		// scan has really reported: on a setup where that region was never drawn, IsActive stays
		// false forever and this would silently switch the alarm off altogether. Both the
		// Telegram/301 alert below and the VIP Key check further down share this same gate - a
		// manual repair makes either reading equally meaningless.
		bool readingUntrusted = _settings.OnlyWhenGenieActive && GenieStatusTracker.HasReading && !GenieStatusTracker.IsActive;

		if (shouldAlert && !readingUntrusted)
		{
			_logger.LogInformation((EmptySlot == 0)
				? "Envanter tamamen dolu (0 boş slot) algılandı. Uyarı gönderiliyor."
				: $"Envanterde boş slot sayısı {EmptySlot} olarak algılandı. Uyarı gönderiliyor.");

			try
			{
				// AppClient.SendCommandAsync throws synchronously when the client is not connected.
				// Uncaught, that exception escapes the workflow loop and permanently kills the
				// InventorySlotAlert workflow, so the alert would never fire again.
				AppClient.SendCommandAsync("301");
			}
			catch (Exception ex)
			{
				_logger.LogWarning("Envanter uyarısı sunucuya gönderilemedi (alarm sesi panelde çalar, bu yüzden panele bağlı olmanız gerekir): " + ex.Message);
			}

			_ = TelegramNotifier.SendAsync("Envanter doldu, kontrol etmen gerekiyor.");
		}
		else if (shouldAlert && readingUntrusted)
		{
			_logger.LogDebug("Envanter uyarısı atlandı: Genie kapalı (farm dışı okuma).");
		}

		// İstisna: VIP Key transferi kendi ayrı eşiğiyle tetiklenir (InventorySlotAlert'in
		// LowSlotThreshold'undan bağımsız) - aynı debounce'lu ölçümü (timeSinceConfirmedOpen,
		// _lastNonZeroValue, _consecutiveZeroReadings) paylaşır, sadece "kaç boş slot kaldığında"
		// sorusuna farklı bir cevap verir, operatörün seçtiği değere göre.
		//
		// Genie şartı burada kasıtlı olarak daha katı: yukarıdaki Telegram/301 uyarısı sadece
		// "Genie'nin KAPALI olduğu doğrulandıysa" engelleniyor (readingUntrusted) - "durum
		// bilinmiyor" (Genie İkonu alanı hiç çizilmemiş) hâli serbest sayılıyor, çünkü o sadece bir
		// bildirim. VIP Key ise envantere fiziksel sağ tık dizisi uyguluyor; "durum bilinmiyor"u da
		// "çalıştırma" sayıp Genie doğrulanmış şekilde AÇIK okunmadığı her durumda tetiklenmiyor -
		// aksi hâlde Genie İkonu alanı hiç ayarlanmamışken veya Genie gerçekten kapalıyken sürekli
		// sağ tık atmaya devam ederdi.
		bool genieConfirmedActive = GenieStatusTracker.HasReading && GenieStatusTracker.IsActive;
		(bool shouldTriggerVipKey, bool _) = Evaluate(EmptySlot, Settings.Instance.ScreenCapture.VIPKeyTransfer.EmptySlotThreshold, timeSinceConfirmedOpen, _lastNonZeroValue, _consecutiveZeroReadings);
		if (shouldTriggerVipKey && genieConfirmedActive)
		{
			_logger.LogInformation($"VIP Key eşiği aşıldı (boş slot: {EmptySlot}). Transfer tetikleniyor.");
			InventoryFullSignal.Raise();
		}
		else if (shouldTriggerVipKey && !genieConfirmedActive)
		{
			_logger.LogDebug("VIP Key eşiği aşıldı ama tetiklenmedi: Genie'nin aktif olduğu doğrulanamadı.");
		}
	}
}
