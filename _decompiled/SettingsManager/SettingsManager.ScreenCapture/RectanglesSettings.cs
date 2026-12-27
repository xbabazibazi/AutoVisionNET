using System.Collections.Generic;
using EVOX.Data;
using EVOX.Data.Models;

namespace SettingsManager.ScreenCapture;

public class RectanglesSettings
{
	private static readonly string[] AreaNames = new string[20]
	{
		"AcceptParty", "Genie", "ChatWindow", "BuffLine", "Weapons", "Inventory",
		"MagicBag", "Town", "Party", "Info", "LeftBotMenu", "WeaponInventory", "GenieStatus",
		"PressOk", "VIPKeyBoxButton", "VIPKeySourceGrid", "VIPKeyBoxOpenConfirm", "VIPKeyBoxCloseButton",
		"VIPKeyQuantityConfirm", "VIPKeySlotsArea"
	};

	private readonly DbManager _dbManager;

	/// <summary>
	/// Where the weapon swap looks for a replacement in the bag. Separate from <see cref="Inventory"/>
	/// so the search can be narrowed to the rows the spare weapons live in without also narrowing
	/// the empty-slot count, which needs to see the whole bag. Left unset it falls back to
	/// <see cref="Inventory"/>.
	/// </summary>
	public RectangleSettings WeaponInventory
	{
		get
		{
			return Get("WeaponInventory");
		}
		set
		{
			Set(value, "WeaponInventory");
		}
	}

	public RectangleSettings AcceptParty
	{
		get
		{
			return Get("AcceptParty");
		}
		set
		{
			Set(value, "AcceptParty");
		}
	}

	public RectangleSettings Genie
	{
		get
		{
			return Get("Genie");
		}
		set
		{
			Set(value, "Genie");
		}
	}

	/// <summary>
	/// Where the "Genie is active" status icon appears - separate from <see cref="Genie"/> (the
	/// start button's area), since the icon and the button don't sit at the same screen location.
	/// </summary>
	public RectangleSettings GenieStatus
	{
		get
		{
			return Get("GenieStatus");
		}
		set
		{
			Set(value, "GenieStatus");
		}
	}

	/// <summary>
	/// Where the center-screen "Press OK" death-confirmation dialog appears - a big, clear system
	/// message rather than a small icon, so it is a more reliable trigger than
	/// <see cref="Party"/>'s own death detection.
	/// </summary>
	public RectangleSettings PressOk
	{
		get
		{
			return Get("PressOk");
		}
		set
		{
			Set(value, "PressOk");
		}
	}

	public RectangleSettings ChatWindow
	{
		get
		{
			return Get("ChatWindow");
		}
		set
		{
			Set(value, "ChatWindow");
		}
	}

	public RectangleSettings BuffLine
	{
		get
		{
			return Get("BuffLine");
		}
		set
		{
			Set(value, "BuffLine");
		}
	}

	public RectangleSettings Weapons
	{
		get
		{
			return Get("Weapons");
		}
		set
		{
			Set(value, "Weapons");
		}
	}

	public RectangleSettings Inventory
	{
		get
		{
			return Get("Inventory");
		}
		set
		{
			Set(value, "Inventory");
		}
	}

	public RectangleSettings MagicBag
	{
		get
		{
			return Get("MagicBag");
		}
		set
		{
			Set(value, "MagicBag");
		}
	}

	public RectangleSettings Town
	{
		get
		{
			return Get("Town");
		}
		set
		{
			Set(value, "Town");
		}
	}

	public RectangleSettings Party
	{
		get
		{
			return Get("Party");
		}
		set
		{
			Set(value, "Party");
		}
	}

	public RectangleSettings Info
	{
		get
		{
			return Get("Info");
		}
		set
		{
			Set(value, "Info");
		}
	}

	public RectangleSettings LeftBotMenu
	{
		get
		{
			return Get("LeftBotMenu");
		}
		set
		{
			Set(value, "LeftBotMenu");
		}
	}

	/// <summary>
	/// The single button that opens the VIP Key ("ek kasa") box - and, clicked again, closes it.
	/// </summary>
	public RectangleSettings VIPKeyBoxButton
	{
		get
		{
			return Get("VIPKeyBoxButton");
		}
		set
		{
			Set(value, "VIPKeyBoxButton");
		}
	}

	/// <summary>
	/// One rectangle covering only the top 3 rows of the 4-row inventory grid (the bottom row
	/// holds broken/burnt weapons for the weapon-swap feature and must never be swept into the
	/// VIP Key box). Subdivided at runtime into a 3 rows x 7 columns grid of slot centers.
	/// </summary>
	public RectangleSettings VIPKeySourceGrid
	{
		get
		{
			return Get("VIPKeySourceGrid");
		}
		set
		{
			Set(value, "VIPKeySourceGrid");
		}
	}

	/// <summary>
	/// Where a distinctive visual that only appears once the VIP Key box is actually open shows
	/// up on screen - checked after clicking VIPKeyBoxButton so the transfer only starts
	/// right-clicking once the box is confirmed open, instead of after a blind guessed delay.
	/// </summary>
	public RectangleSettings VIPKeyBoxOpenConfirm
	{
		get
		{
			return Get("VIPKeyBoxOpenConfirm");
		}
		set
		{
			Set(value, "VIPKeyBoxOpenConfirm");
		}
	}

	/// <summary>
	/// The VIP Key box's own close ("X") button, in its top-right corner - a separate screen
	/// element from <see cref="VIPKeyBoxButton"/>, which only opens the box.
	/// </summary>
	public RectangleSettings VIPKeyBoxCloseButton
	{
		get
		{
			return Get("VIPKeyBoxCloseButton");
		}
		set
		{
			Set(value, "VIPKeyBoxCloseButton");
		}
	}

	/// <summary>
	/// Where the quantity-confirm dialog's "Tamam" (OK) button appears - stackable items pop this
	/// dialog up after a right-click instead of transferring immediately, asking how many to send.
	/// Searched once right after every slot's right-click; clicked at the matched point (not a
	/// separately drawn button) when found, so a mis-sized search area still lands the click on
	/// the button itself rather than some fixed offset from it.
	/// </summary>
	public RectangleSettings VIPKeyQuantityConfirm
	{
		get
		{
			return Get("VIPKeyQuantityConfirm");
		}
		set
		{
			Set(value, "VIPKeyQuantityConfirm");
		}
	}

	/// <summary>
	/// The whole visible slot grid of the VIP Key box - not a single spot, the same way
	/// <see cref="Inventory"/> covers the whole bag. Checked once at the end of the sweep by
	/// counting how many of its slots still match the "empty" template; zero matches means the
	/// box has no room left, the same reasoning InventorySlotAlert already uses for the regular
	/// bag, just a one-shot read instead of a continuous poll.
	/// </summary>
	public RectangleSettings VIPKeySlotsArea
	{
		get
		{
			return Get("VIPKeySlotsArea");
		}
		set
		{
			Set(value, "VIPKeySlotsArea");
		}
	}

	public RectanglesSettings(DbManager dbManager)
	{
		_dbManager = dbManager;
	}

	private RectangleSettings Get(string name)
	{
		return _dbManager.GetRectangleSettings(name);
	}

	private void Set(RectangleSettings settings, string expectedName)
	{
		if (settings.Name != expectedName)
		{
			settings.Name = expectedName;
		}
		_dbManager.SetRectangleSettings(settings);
	}

	public string ActiveProfileName
	{
		get
		{
			return _dbManager.GetSetting<string>("ResolutionProfileMeta", "ActiveProfile");
		}
		set
		{
			_dbManager.SetSetting("ResolutionProfileMeta", "ActiveProfile", value);
		}
	}

	public List<string> ListProfiles()
	{
		return _dbManager.ListResolutionProfiles();
	}

	public void SaveAsProfile(string profileName)
	{
		foreach (string areaName in AreaNames)
		{
			_dbManager.SaveAreaToProfile(profileName, Get(areaName));
		}
		ActiveProfileName = profileName;
	}

	public bool LoadProfile(string profileName)
	{
		bool anyApplied = false;
		foreach (string areaName in AreaNames)
		{
			RectangleSettings saved = _dbManager.GetAreaFromProfile(profileName, areaName);
			if (saved != null)
			{
				Set(saved, areaName);
				anyApplied = true;
			}
		}
		if (anyApplied)
		{
			ActiveProfileName = profileName;
		}
		return anyApplied;
	}

	public void DeleteProfile(string profileName)
	{
		_dbManager.DeleteResolutionProfile(profileName);
	}
}
