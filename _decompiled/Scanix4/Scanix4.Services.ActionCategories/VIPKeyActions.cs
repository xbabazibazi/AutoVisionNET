using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using InputInterceptorNS;
using InputManager;
using Scanix4.Core;
using Scanix4.Models;
using Scanix4.Services.BaseClasses;
using SettingsManager;
using SettingsManager.ScreenCapture;
using SimpleLogger;
using SnapNetClient;

namespace Scanix4.Services.ActionCategories;

/// <summary>
/// Opens the VIP Key ("ek kasa") box, confirms with a real image match that it is actually open,
/// then sweeps every item sitting in a fixed 3x7 grid of inventory slots into it with a single
/// right-click per slot - no drag, no drop target: right-clicking an item while the box is open
/// sends it straight there, the same quick-move behaviour the weapon-swap feature's
/// right-click-to-equip already relies on (see WeaponSwapTasks). The right-click sweep itself
/// stays pure fixed-coordinate (no per-item template), but opening the box is confirmed visually
/// first - a blind guessed delay here would risk right-clicking 21 slots into a box that never
/// actually opened.
/// </summary>
public class VIPKeyActions(InputUtils inputUtils, Logger logger) : BaseActions(inputUtils, logger)
{
	// The real inventory is 4 rows x 7 columns; the bottom row holds broken/burnt weapons used by
	// the weapon-swap feature (WeaponSwapTasks/WeaponSwapPlan) and must never be swept into the
	// VIP Key box, so VIPKeySourceGrid is only ever drawn over the top 3 rows.
	private const int GridRows = 3;

	private const int GridColumns = 7;

	// How long to keep checking for the "box is open" visual after clicking, and how often.
	// Starting points only - tune against the real client once a real template exists.
	private const int BoxOpenConfirmTimeoutMs = 3000;

	private const int BoxOpenConfirmPollIntervalMs = 400;

	private const double BoxOpenConfirmThreshold = 0.9;

	// Stackable items pop a "how many to send" dialog after the right-click instead of
	// transferring immediately. Checked once right after every slot's click; two quick attempts
	// is enough to catch the dialog's render without adding real delay to the (far more common)
	// non-stacked items, which never show it at all.
	private const int QuantityConfirmCheckAttempts = 2;

	private const int QuantityConfirmPollIntervalMs = 150;

	private const double QuantityConfirmThreshold = 0.9;

	private const int QuantityConfirmSettleDelayMs = 300;

	private const int BoxCloseSettleDelayMs = 400;

	// After clicking the box's own close (X) button, "I" reopens the regular inventory window -
	// closing the VIP box does not bring it back on its own.
	private const int InventoryReopenSettleDelayMs = 500;

	// While the transfer runs, the VIP Key box sits over the inventory region, so every empty-slot
	// reading taken during it counts the box rather than the bag - exactly the situation
	// InventoryScanSuppressor already exists for (the repair dialog). Left unsuppressed, those
	// junk readings also feed InventortyActions' zero-streak state (_consecutiveZeroReadings /
	// _lastNonZeroValue), which is what the "is this 0 real?" debounce is built on.
	//
	// A short window refreshed on every slot is used instead of one long window covering the whole
	// sweep: SuppressFor never shortens an existing window, so refreshing keeps the suppression
	// alive however long the sweep takes, while a transfer that dies mid-way (exception, cancel)
	// lets suppression lapse on its own a few seconds later instead of blinding the alert for a
	// fixed long stretch.
	private static readonly TimeSpan ScanSuppressionWindow = TimeSpan.FromSeconds(10.0);

	private readonly ScreenCaptureSettings _settings = Settings.Instance.ScreenCapture;

	public async Task TransferToVIPKeyAsync(CancellationToken cancellationToken = default)
	{
		Rectangle boxButtonArea = _settings.RectanglesSettings.VIPKeyBoxButton.GetRectangle();
		Rectangle sourceGridArea = _settings.RectanglesSettings.VIPKeySourceGrid.GetRectangle();
		Rectangle boxOpenConfirmArea = _settings.RectanglesSettings.VIPKeyBoxOpenConfirm.GetRectangle();
		Rectangle boxCloseButtonArea = _settings.RectanglesSettings.VIPKeyBoxCloseButton.GetRectangle();

		if (boxButtonArea.Width <= 0 || boxButtonArea.Height <= 0)
		{
			Logger.LogWarning("VIP Key'e item atma: 'VIP Key Kutu Butonu' alanı ayarlanmamış.");
			return;
		}
		if (sourceGridArea.Width <= 0 || sourceGridArea.Height <= 0)
		{
			Logger.LogWarning("VIP Key'e item atma: 'VIP Key Kaynak Izgara' alanı ayarlanmamış.");
			return;
		}
		if (boxOpenConfirmArea.Width <= 0 || boxOpenConfirmArea.Height <= 0)
		{
			Logger.LogWarning("VIP Key'e item atma: 'VIP Key Kutusu Açık Teyidi' alanı ayarlanmamış.");
			return;
		}
		if (boxCloseButtonArea.Width <= 0 || boxCloseButtonArea.Height <= 0)
		{
			Logger.LogWarning("VIP Key'e item atma: 'VIP Key Kutusu Kapat (X)' alanı ayarlanmamış.");
			return;
		}

		Point boxButtonCenter = CenterOf(boxButtonArea);
		Point boxCloseButtonCenter = CenterOf(boxCloseButtonArea);
		List<Point> slotCenters = ComputeGridCellCenters(sourceGridArea, GridRows, GridColumns);

		// Suppress before the very first click: the box can be on screen - and over the inventory
		// region - before the open-confirm poll below even returns.
		InventoryScanSuppressor.SuppressFor(ScanSuppressionWindow);

		Logger.LogInformation("VIP Key'e item atma: kutu açılıyor.");
		MoveAndLeftClick(boxButtonCenter);

		if (!await WaitForBoxOpenAsync(boxOpenConfirmArea, cancellationToken))
		{
			// Unknown real state at this point: the click may have silently failed, or it may
			// have opened the box while the confirm template simply doesn't match yet (e.g. not
			// captured on this machine). Clicking again blind could just as easily close an
			// actually-open box as open a closed one, so the safest move is to stop and let the
			// operator look, not guess by right-clicking into whatever is actually on screen.
			Logger.LogWarning("VIP Key'e item atma: kutunun açıldığı teyit edilemedi, süreç durduruldu.");
			return;
		}

		Logger.LogInformation("VIP Key'e item atma: kutu açık teyit edildi, item gönderimi başlıyor.");

		Rectangle quantityConfirmArea = _settings.RectanglesSettings.VIPKeyQuantityConfirm.GetRectangle();
		bool hasQuantityConfirmArea = quantityConfirmArea.Width > 0 && quantityConfirmArea.Height > 0;
		if (!hasQuantityConfirmArea)
		{
			Logger.LogDebug("VIP Key'e item atma: 'VIP Key Adet Onayı' alanı ayarlanmamış - adetli (stack'li) itemler atlanabilir.");
		}

		using ImageSearchService quantityConfirmService = hasQuantityConfirmArea
			? new ImageSearchService(new SearchConfig
			{
				TemplatePath = TemplateResolver.Resolve("VIPKeyQuantityConfirm", "Images/VIPKeyQuantityConfirm.jpg"),
				SearchArea = quantityConfirmArea,
				Threshold = QuantityConfirmThreshold,
				UseColor = true,
				Mode = MatchMode.SingleMatch
			}, Logger)
			: null;

		int slotIndex = 0;
		foreach (Point slotCenter in slotCenters)
		{
			cancellationToken.ThrowIfCancellationRequested();
			// Refreshed per slot so the window always extends past the end of the sweep, whatever
			// the slot count or the per-item delays add up to.
			InventoryScanSuppressor.SuppressFor(ScanSuppressionWindow);
			slotIndex++;
			Logger.LogDebug($"VIP Key'e item atma: slot {slotIndex}/{slotCenters.Count} gönderiliyor.");
			// Fast variant: each slot is a fixed, independent target, so there is nothing to
			// protect by parking the cursor at (400,400) between them - that only added a wasted
			// round trip on every single item.
			MoveAndRightClickFast(slotCenter);

			if (quantityConfirmService != null)
			{
				await HandleQuantityConfirmIfPresentAsync(quantityConfirmService, slotIndex, cancellationToken);
			}
		}

		ReportIfBoxIsFull();

		Logger.LogInformation("VIP Key'e item atma: kutu kapatılıyor (X).");
		MoveAndLeftClick(boxCloseButtonCenter);
		await Task.Delay(BoxCloseSettleDelayMs, cancellationToken);

		Logger.LogInformation("VIP Key'e item atma: envanter yeniden açılıyor (I).");
		_inputUtils.SimulateKeyPress(KeyCode.I, 100);
		await Task.Delay(InventoryReopenSettleDelayMs, cancellationToken);
		// One last refresh: the inventory window needs a moment to finish redrawing after "I", and
		// a count taken mid-redraw is the same kind of junk reading as one taken behind the box.
		InventoryScanSuppressor.SuppressFor(ScanSuppressionWindow);
	}

	/// <summary>
	/// Polls <see cref="RectanglesSettings.VIPKeyBoxOpenConfirm"/> for the "box is open" template
	/// until it matches or <see cref="BoxOpenConfirmTimeoutMs"/> runs out. Returns false on timeout
	/// - callers must not proceed to right-click slots without a confirmed open box.
	/// </summary>
	private async Task<bool> WaitForBoxOpenAsync(Rectangle searchArea, CancellationToken cancellationToken)
	{
		SearchConfig confirmConfig = new SearchConfig
		{
			TemplatePath = TemplateResolver.Resolve("VIPKeyBoxOpenConfirm", "Images/VIPKeyBoxOpen.jpg"),
			SearchArea = searchArea,
			Threshold = BoxOpenConfirmThreshold,
			UseColor = true,
			Mode = MatchMode.SingleMatch
		};

		int maxAttempts = (int)Math.Ceiling((double)BoxOpenConfirmTimeoutMs / BoxOpenConfirmPollIntervalMs);
		using ImageSearchService confirmService = new ImageSearchService(confirmConfig, Logger);
		// Without this, an unassigned template and an assigned-but-never-matching one both end as
		// the same "teyit edilemedi" line after the full timeout, giving the operator no way to
		// tell "I still have to capture this image" apart from "my image/area is wrong" - the
		// single most likely thing to go wrong on a fresh install, since no VIPKey template ships
		// with the package. ReportIfBoxIsFull already guards its own search the same way.
		if (!confirmService.IsUsable)
		{
			Logger.LogWarning("VIP Key'e item atma: 'VIP Key Kutusu Açık' şablonu atanmamış veya dosyası bulunamadı (" + confirmConfig.TemplatePath + ") - kutunun açıldığı teyit edilemez. Şablon Yöneticisi'nden bu görseli atayın.");
			return false;
		}
		for (int attempt = 1; attempt <= maxAttempts; attempt++)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (confirmService.Search() is Point)
			{
				return true;
			}
			await Task.Delay(BoxOpenConfirmPollIntervalMs, cancellationToken);
		}
		return false;
	}

	/// <summary>
	/// Checks whether the stackable-item quantity-confirm dialog ("kaç adet gönderilsin? Tamam /
	/// İptal") appeared after the last right-click, and if so clicks its "Tamam" button at the
	/// exact point the template matched (not a separately configured button rectangle, so a
	/// loosely drawn search area still lands the click on the real button). Returns immediately,
	/// without the dialog ever appearing, for the common non-stacked-item case.
	/// </summary>
	private async Task HandleQuantityConfirmIfPresentAsync(ImageSearchService quantityConfirmService, int slotIndex, CancellationToken cancellationToken)
	{
		for (int attempt = 1; attempt <= QuantityConfirmCheckAttempts; attempt++)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (quantityConfirmService.Search() is Point confirmPoint)
			{
				Logger.LogDebug($"VIP Key'e item atma: slot {slotIndex} adetli (stack'li) item - onay penceresi görüldü, Tamam'a tıklanıyor.");
				MoveAndLeftClickFast(confirmPoint);
				await Task.Delay(QuantityConfirmSettleDelayMs, cancellationToken);
				return;
			}
			if (attempt < QuantityConfirmCheckAttempts)
			{
				await Task.Delay(QuantityConfirmPollIntervalMs, cancellationToken);
			}
		}
	}

	/// <summary>
	/// One-shot check, taken right after the sweep finishes: counts how many of VIPKeySlotsArea's
	/// slots still match the "empty" template - the same CountMatches approach
	/// <see cref="InventortyActions.OnInventorySlotAlert"/> already uses for the regular bag, just
	/// a single read instead of a continuous poll. A real UI rarely shows a dedicated "box is
	/// full" banner, but it always stops showing empty slots once it is - counting what IS there
	/// is far more reliable than hunting for a "dolu" visual that may not exist at all. Reported
	/// the same way the regular inventory-full alert already is (a panel command plus a Telegram
	/// message), not a new notification channel. Silently does nothing if the area or template
	/// was never configured - this is a bonus heads-up, not something the transfer depends on.
	/// </summary>
	private void ReportIfBoxIsFull()
	{
		Rectangle slotsArea = _settings.RectanglesSettings.VIPKeySlotsArea.GetRectangle();
		if (slotsArea.Width <= 0 || slotsArea.Height <= 0)
		{
			// LogInformation, not LogDebug: the default log level is Info, so a Debug line here
			// would be invisible to the operator and "nothing happened" would look identical
			// whether this is unconfigured, the template is unassigned, or the box genuinely
			// wasn't full - no way to tell them apart from the log.
			Logger.LogInformation("VIP Key'e item atma: 'VIP Key Slot Alanı' ayarlanmamış - dolu kontrolü atlanıyor.");
			return;
		}

		SearchConfig emptySlotConfig = new SearchConfig
		{
			TemplatePath = TemplateResolver.Resolve("VIPKeyEmptySlot", "Images/VIPKeyEmptySlot.jpg"),
			SearchArea = slotsArea,
			// Matches InventorySlotAlert's own EmptyInventorySlot threshold - a small, repeated,
			// simple icon benefits from as tight a match as this.
			Threshold = 0.99,
			UseColor = true,
			Mode = MatchMode.CountMatches
		};
		using ImageSearchService emptySlotService = new ImageSearchService(emptySlotConfig, Logger);
		// IsUsable guards against a missing/unassigned template: GetSafeResult() would otherwise
		// return 0 for "not usable" exactly as it would for "usable and genuinely zero empty
		// slots", and the former must never be read as "the box is full".
		if (!emptySlotService.IsUsable)
		{
			Logger.LogInformation("VIP Key'e item atma: 'VIP Key Boş Slotu' şablonu atanmamış veya dosyası bulunamadı - dolu kontrolü atlanıyor.");
			return;
		}
		int emptySlots = (int)emptySlotService.Search();
		Logger.LogInformation($"VIP Key'e item atma: kasa dolu kontrolü - {emptySlots} boş slot bulundu.");
		if (emptySlots > 0)
		{
			return;
		}

		Logger.LogWarning("VIP Key'e item atma: kasada boş slot görünmüyor, dolu olabilir - operatöre bildirim gönderiliyor.");
		try
		{
			// AppClient.SendCommandAsync throws synchronously when the client is not connected -
			// same gotcha InventortyActions' own alert already works around.
			AppClient.SendCommandAsync("VIPKEY:FULL");
		}
		catch (Exception ex)
		{
			Logger.LogWarning("VIP Key dolu bildirimi panele gönderilemedi: " + ex.Message);
		}

		_ = TelegramNotifier.SendAsync("VIP Key kasası dolu, boşaltman gerekiyor.");
	}

	/// <summary>
	/// Divides <paramref name="area"/> into <paramref name="rows"/> x <paramref name="columns"/>
	/// equal cells and returns each cell's center, row-major (row 0 left-to-right, then row 1,
	/// ...). Pure arithmetic - no pixel inspection, so it works on whatever rectangle the operator
	/// draws.
	/// </summary>
	internal static List<Point> ComputeGridCellCenters(Rectangle area, int rows, int columns)
	{
		List<Point> centers = new List<Point>(rows * columns);
		double cellWidth = (double)area.Width / columns;
		double cellHeight = (double)area.Height / rows;
		for (int row = 0; row < rows; row++)
		{
			for (int col = 0; col < columns; col++)
			{
				int x = area.X + (int)Math.Round((col + 0.5) * cellWidth);
				int y = area.Y + (int)Math.Round((row + 0.5) * cellHeight);
				centers.Add(new Point(x, y));
			}
		}
		return centers;
	}

	private static Point CenterOf(Rectangle rect)
	{
		return new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
	}
}
