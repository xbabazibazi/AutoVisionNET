using System;

namespace Scanix4.Services;

/// <summary>
/// Bridges "bag is genuinely full" from deep inside
/// <see cref="Scanix4.Services.ActionCategories.InventortyActions"/> up to the high-level
/// orchestration in UI2.ScreenCapture.ScreenCaptureMainForm, which owns the
/// WorkflowEngine/IAttack/IMacroForm references InventortyActions itself has no access to - the
/// same bridging pattern <see cref="GenieStatusTracker"/> already uses, just the other direction
/// (push instead of poll).
/// </summary>
public static class InventoryFullSignal
{
	public static event Action? Raised;

	public static void Raise()
	{
		Raised?.Invoke();
	}
}
