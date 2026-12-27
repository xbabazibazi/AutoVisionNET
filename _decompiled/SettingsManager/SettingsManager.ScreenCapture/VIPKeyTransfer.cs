using System;
using EVOX.Data;

namespace SettingsManager.ScreenCapture;

public class VIPKeyTransfer : ScreenCaptureSettingsBase
{
	protected override string[] Keys => new string[2] { "IsActive", "EmptySlotThreshold" };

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
	/// How many empty inventory slots must remain before the transfer kicks in - evaluated with
	/// the same debounced measurement InventorySlotAlert already uses, just against this separate
	/// threshold instead of InventorySlotAlert.LowSlotThreshold, so the two features can fire at
	/// different slot counts.
	/// </summary>
	public int EmptySlotThreshold
	{
		get
		{
			return GetSetting<int>("EmptySlotThreshold");
		}
		set
		{
			SetSetting("EmptySlotThreshold", value);
		}
	}

	public VIPKeyTransfer(DbManager dbManager)
		: base(dbManager, "VIPKeyTransfer")
	{
	}

	protected override object GetDefaultValue(string key)
	{
		if (key == "IsActive")
		{
			return false;
		}
		if (key == "EmptySlotThreshold")
		{
			return 3;
		}
		throw new ArgumentException("Bilinmeyen ayar: " + key);
	}
}
