using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using EVOX.Data.Models;
using Scanix4;
using SettingsManager;
using SettingsManager.ScreenCapture;
using UI2.Interfaces;

namespace UI2.ScreenCapture;

public class SettingsForm : Form, ISettingsForm
{
	private readonly RectanglesSettings _settings = Settings.Instance.ScreenCapture.RectanglesSettings;

	/// <summary>
	/// Set by Form1 right after ScreenCaptureMainForm exists (this form is constructed first), so
	/// "Değişiklikleri Uygula" can rebuild the running task graph without restarting the app.
	/// </summary>
	public WorkflowEngine? WorkflowEngine { get; set; }

	private readonly List<AreaDefinition> _areaDefinitions = new List<AreaDefinition>();

	private readonly ToolTip _toolTip = new ToolTip();

	private IContainer components = null;

	private Label lblTitle;

	private Panel pnlContainer;

	private Label labelParty;

	private Label labelTown;

	private Label labelMagicBag;

	private Button buttonParty;

	private Button buttonTown;

	private Label labelAcceptPartyCoordinates;

	private Label labelInventory;

	private Label labelWeaponInventory;

	private Label labelGenieStatus;

	private Button buttonGenieStatus;

	private Label labelPressOk;

	private Button buttonPressOk;

	private Label labelVIPKeyBoxButton;

	private Button buttonVIPKeyBoxButton;

	private Label labelVIPKeySourceGrid;

	private Button buttonVIPKeySourceGrid;

	private Label labelVIPKeyBoxOpenConfirm;

	private Button buttonVIPKeyBoxOpenConfirm;

	private Label labelVIPKeyBoxCloseButton;

	private Button buttonVIPKeyBoxCloseButton;

	private Label labelVIPKeyQuantityConfirm;

	private Button buttonVIPKeyQuantityConfirm;

	private Label labelVIPKeySlotsArea;

	private Button buttonVIPKeySlotsArea;

	private Button buttonMagicBag;

	private Label labelBuffLine;

	private Label labelStopMacrosWhenGenieStoppedCoordinates;

	private Label labelChatWindowCoordinates;

	private Button buttonBuffLine;

	private Label labelWeapons;

	private Button buttonStopMacrosWhenGenieStopped;

	private Button buttonInventory;

	private Button buttonWeaponInventory;

	private Button buttonChatWindowReSaveCoordinates;

	private Button buttonAcceptPartySaveCoordinates;

	private Button buttonWeapons;

	private Button buttonInfo;

	private Label labelInfo;

	private Button btnHide;

	private Label labelLeftBotMenu;

	private Button buttonLeftBotMenu;

	private ComboBox cmbResolutionProfile;

	public SettingsForm()
	{
		InitializeComponent();
		InitializeAreaDefinitions();
		ThemeAreaButtons();
		InitializeSettings();
		WireUpAllEvents();
		LoadAllSettings();
		InitializeResolutionProfileBar();
	}

	private static readonly HashSet<string> ScreenTargetGroup = new HashSet<string> { "Town", "Party", "Info", "LeftBotMenu" };

	private void ThemeAreaButtons()
	{
		foreach (AreaDefinition area in _areaDefinitions)
		{
			bool isScreenTarget = ScreenTargetGroup.Contains(area.SettingName);
			area.Button.BackColor = Color.FromArgb(60, 65, 80);
			area.Button.ForeColor = Color.White;
			area.Button.FlatStyle = FlatStyle.Flat;
			area.Button.FlatAppearance.BorderSize = 1;
			area.Button.FlatAppearance.BorderColor = isScreenTarget
				? Color.FromArgb(95, 80, 115)
				: Color.FromArgb(70, 100, 115);
			area.Button.UseVisualStyleBackColor = false;
		}
	}

	private void InitializeResolutionProfileBar()
	{
		Panel pnlProfile = new Panel
		{
			Dock = DockStyle.Bottom,
			Height = 82,
			BorderStyle = BorderStyle.FixedSingle,
			BackColor = Color.FromArgb(28, 32, 43)
		};
		Label lbl = new Label
		{
			Text = "Çözünürlük Profili:",
			AutoSize = true,
			ForeColor = Color.White,
			BackColor = Color.Transparent,
			Location = new Point(8, 12)
		};
		cmbResolutionProfile = new ComboBox
		{
			Location = new Point(140, 8),
			Width = 160,
			DropDownStyle = ComboBoxStyle.DropDownList,
			ForeColor = Color.Black,
			BackColor = Color.White
		};
		Button btnLoad = new Button
		{
			Text = "Yükle",
			Location = new Point(310, 6),
			Size = new Size(75, 30),
			ForeColor = Color.White,
			BackColor = Color.FromArgb(60, 65, 80),
			FlatStyle = FlatStyle.Flat,
			UseVisualStyleBackColor = false,
			AutoEllipsis = true,
			TextAlign = ContentAlignment.MiddleCenter
		};
		btnLoad.FlatAppearance.BorderSize = 0;
		btnLoad.Click += BtnLoadProfile_Click;
		Button btnSave = new Button
		{
			Text = "Farklı Kaydet...",
			Location = new Point(393, 6),
			Size = new Size(130, 30),
			ForeColor = Color.White,
			BackColor = Color.FromArgb(60, 65, 80),
			FlatStyle = FlatStyle.Flat,
			UseVisualStyleBackColor = false,
			AutoEllipsis = true,
			TextAlign = ContentAlignment.MiddleCenter
		};
		btnSave.FlatAppearance.BorderSize = 0;
		btnSave.Click += BtnSaveProfile_Click;
		Button btnDelete = new Button
		{
			Text = "Sil",
			Location = new Point(531, 6),
			Size = new Size(60, 30),
			ForeColor = Color.White,
			BackColor = Color.FromArgb(90, 50, 50),
			FlatStyle = FlatStyle.Flat,
			UseVisualStyleBackColor = false,
			AutoEllipsis = true,
			TextAlign = ContentAlignment.MiddleCenter
		};
		btnDelete.FlatAppearance.BorderSize = 0;
		btnDelete.Click += BtnDeleteProfile_Click;
		Button btnReload = new Button
		{
			Text = "Değişiklikleri Uygula",
			Location = new Point(8, 44),
			Size = new Size(220, 30),
			ForeColor = Color.White,
			BackColor = Color.FromArgb(50, 90, 70),
			FlatStyle = FlatStyle.Flat,
			UseVisualStyleBackColor = false,
			AutoEllipsis = true,
			TextAlign = ContentAlignment.MiddleCenter
		};
		btnReload.FlatAppearance.BorderSize = 0;
		btnReload.Click += BtnReloadTasks_Click;
		pnlProfile.Controls.Add(lbl);
		pnlProfile.Controls.Add(cmbResolutionProfile);
		pnlProfile.Controls.Add(btnLoad);
		pnlProfile.Controls.Add(btnSave);
		pnlProfile.Controls.Add(btnDelete);
		pnlProfile.Controls.Add(btnReload);
		Controls.Add(pnlProfile);
		pnlProfile.BringToFront();
		base.ClientSize = new Size(base.ClientSize.Width, base.ClientSize.Height + 82);
		pnlContainer.PerformLayout();
		PerformLayout();
		RefreshProfileList();
	}

	private void RefreshProfileList()
	{
		string active = _settings.ActiveProfileName;
		cmbResolutionProfile.Items.Clear();
		foreach (string profile in _settings.ListProfiles())
		{
			cmbResolutionProfile.Items.Add(profile);
		}
		if (!string.IsNullOrEmpty(active) && cmbResolutionProfile.Items.Contains(active))
		{
			cmbResolutionProfile.SelectedItem = active;
		}
	}

	private void BtnLoadProfile_Click(object sender, EventArgs e)
	{
		if (cmbResolutionProfile.SelectedItem is not string profileName)
		{
			MessageBox.Show(this, "Önce bir profil seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}
		if (_settings.LoadProfile(profileName))
		{
			LoadAllSettings();
			MessageBox.Show(this, "'" + profileName + "' profili uygulandı.", "Tamam", MessageBoxButtons.OK, MessageBoxIcon.Information);
		}
		else
		{
			MessageBox.Show(this, "Bu profilde kayıtlı ayar bulunamadı.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
	}

	private void BtnSaveProfile_Click(object sender, EventArgs e)
	{
		using SimpleTextPromptForm prompt = new SimpleTextPromptForm("Profil Kaydet", "Profil adı (örn. 1920x1080):", cmbResolutionProfile.Text);
		if (prompt.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(prompt.ResultText))
		{
			return;
		}
		string profileName = prompt.ResultText.Trim();
		_settings.SaveAsProfile(profileName);
		RefreshProfileList();
		cmbResolutionProfile.SelectedItem = profileName;
		MessageBox.Show(this, "Mevcut ayarlar '" + profileName + "' profili olarak kaydedildi.", "Tamam", MessageBoxButtons.OK, MessageBoxIcon.Information);
	}

	private void BtnDeleteProfile_Click(object sender, EventArgs e)
	{
		if (cmbResolutionProfile.SelectedItem is not string profileName)
		{
			return;
		}
		if (MessageBox.Show(this, "'" + profileName + "' profili silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
		{
			_settings.DeleteProfile(profileName);
			RefreshProfileList();
		}
	}

	private async void BtnReloadTasks_Click(object sender, EventArgs e)
	{
		if (WorkflowEngine == null)
		{
			MessageBox.Show(this, "Servis motoru henüz hazır değil.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}
		Button button = (Button)sender;
		button.Enabled = false;
		string originalText = button.Text;
		button.Text = "Uygulanıyor...";
		try
		{
			await WorkflowEngine.ReloadTasksAsync();
			MessageBox.Show(this, "Değişiklikler uygulandı.", "Tamam", MessageBoxButtons.OK, MessageBoxIcon.Information);
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "Değişiklikler uygulanırken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
		finally
		{
			button.Enabled = true;
			button.Text = originalText;
		}
	}

	private void InitializeAreaDefinitions()
	{
		_areaDefinitions.Add(new AreaDefinition("AcceptParty", buttonAcceptPartySaveCoordinates, labelAcceptPartyCoordinates, "Parti Kabul Onayı"));
		_areaDefinitions.Add(new AreaDefinition("Genie", buttonStopMacrosWhenGenieStopped, labelStopMacrosWhenGenieStoppedCoordinates, "Genie Durdurma Kontrolü"));
		_areaDefinitions.Add(new AreaDefinition("ChatWindow", buttonChatWindowReSaveCoordinates, labelChatWindowCoordinates, "Chat Window"));
		_areaDefinitions.Add(new AreaDefinition("BuffLine", buttonBuffLine, labelBuffLine, "Buff Line"));
		_areaDefinitions.Add(new AreaDefinition("Weapons", buttonWeapons, labelWeapons, "Silahlar ve Zırhlar"));
		_areaDefinitions.Add(new AreaDefinition("Inventory", buttonInventory, labelInventory, "Envanter"));
		_areaDefinitions.Add(new AreaDefinition("MagicBag", buttonMagicBag, labelMagicBag, "Magic Bag"));
		_areaDefinitions.Add(new AreaDefinition("Town", buttonTown, labelTown, "Town"));
		_areaDefinitions.Add(new AreaDefinition("Party", buttonParty, labelParty, "Parti Üyeleri"));
		_areaDefinitions.Add(new AreaDefinition("Info", buttonInfo, labelInfo, "Info"));
		_areaDefinitions.Add(new AreaDefinition("LeftBotMenu", buttonLeftBotMenu, labelLeftBotMenu, "Left Bot Menu"));
		// Optional: only the rows the spare weapons sit in. Left unset, the weapon swap falls back
		// to the full Envanter area, so the empty-slot count is never affected by narrowing this.
		_areaDefinitions.Add(new AreaDefinition("WeaponInventory", buttonWeaponInventory, labelWeaponInventory, "Silah Envanteri (boş bırakılırsa Envanter kullanılır)"));
		// Where the "Genie is active" status icon shows up - separate from the "Genie" area above
		// (that one is the start button, which sits somewhere else on screen).
		_areaDefinitions.Add(new AreaDefinition("GenieStatus", buttonGenieStatus, labelGenieStatus, "Genie Aktif İkonu"));
		// The center-screen "Press OK" death-confirmation dialog.
		_areaDefinitions.Add(new AreaDefinition("PressOk", buttonPressOk, labelPressOk, "Ölüm Onayı (Press OK)"));
		_areaDefinitions.Add(new AreaDefinition("VIPKeyBoxButton", buttonVIPKeyBoxButton, labelVIPKeyBoxButton, "VIP Key Kutu Butonu (Aç/Kapat)"));
		_areaDefinitions.Add(new AreaDefinition("VIPKeySourceGrid", buttonVIPKeySourceGrid, labelVIPKeySourceGrid, "VIP Key Kaynak Izgara (Envanterin üst 3 satırı, 3x7)"));
		_areaDefinitions.Add(new AreaDefinition("VIPKeyBoxOpenConfirm", buttonVIPKeyBoxOpenConfirm, labelVIPKeyBoxOpenConfirm, "VIP Key Kutusu Açık Teyidi"));
		_areaDefinitions.Add(new AreaDefinition("VIPKeyBoxCloseButton", buttonVIPKeyBoxCloseButton, labelVIPKeyBoxCloseButton, "VIP Key Kutusu Kapat (X)"));
		_areaDefinitions.Add(new AreaDefinition("VIPKeyQuantityConfirm", buttonVIPKeyQuantityConfirm, labelVIPKeyQuantityConfirm, "VIP Key Adet Onayı (Tamam)"));
		_areaDefinitions.Add(new AreaDefinition("VIPKeySlotsArea", buttonVIPKeySlotsArea, labelVIPKeySlotsArea, "VIP Key Slot Alanı (Boş Sayımı)"));
	}

	private void WireUpAllEvents()
	{
		foreach (AreaDefinition areaDefinition in _areaDefinitions)
		{
			areaDefinition.Button.Tag = areaDefinition;
			areaDefinition.Button.Click += SaveCoordinates_Click;
			areaDefinition.Label.Click += ShowArea_Click;
			AddClearButtonFor(areaDefinition);
		}
	}

	/// <summary>
	/// Adds the small "✕" next to an area's row. Built in code rather than the designer so every
	/// area gets one automatically - including any added later - instead of needing a hand-placed
	/// button each time. Until this existed the only way to change an area was to redraw it; there
	/// was no way to empty one back out again.
	/// </summary>
	private void AddClearButtonFor(AreaDefinition area)
	{
		Button clearButton = new Button
		{
			Text = "✕",
			Tag = area,
			Location = new Point(400, area.Button.Top + 1),
			Size = new Size(26, 26),
			BackColor = Color.FromArgb(70, 55, 58),
			ForeColor = Color.FromArgb(220, 190, 190),
			FlatStyle = FlatStyle.Flat,
			Font = new Font("Segoe UI", 8f, FontStyle.Bold),
			TabStop = false,
			UseVisualStyleBackColor = false
		};
		clearButton.FlatAppearance.BorderSize = 1;
		clearButton.FlatAppearance.BorderColor = Color.FromArgb(95, 70, 72);
		clearButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(120, 60, 60);
		_toolTip.SetToolTip(clearButton, area.DisplayName + " koordinatını temizle");
		clearButton.Click += ClearCoordinates_Click;
		pnlContainer.Controls.Add(clearButton);
		clearButton.BringToFront();
	}

	private void ClearCoordinates_Click(object sender, EventArgs e)
	{
		if (sender is not Button { Tag: AreaDefinition area })
		{
			return;
		}
		RectangleSettings settingsForArea = GetSettingsForArea(area);
		if (settingsForArea == null)
		{
			return;
		}
		if (settingsForArea.Width == 0 && settingsForArea.Height == 0)
		{
			return;
		}
		if (MessageBox.Show(this, "'" + area.DisplayName + "' bölgesinin koordinatı temizlensin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
		{
			return;
		}
		UpdateSetting(settingsForArea, Rectangle.Empty);
		UpdateLabel(area.Label, settingsForArea);
		UpdateSettingsForArea(area, settingsForArea);
	}

	private void LoadAllSettings()
	{
		foreach (AreaDefinition areaDefinition in _areaDefinitions)
		{
			LoadSetting(areaDefinition);
		}
	}

	private AreaDefinition GetAreaDefinitionForLabel(Label label)
	{
		return _areaDefinitions.Find((AreaDefinition a) => a.Label == label);
	}

	private AreaDefinition GetAreaDefinitionForSettingName(string settingName)
	{
		return _areaDefinitions.Find((AreaDefinition a) => a.SettingName == settingName);
	}

	private RectangleSettings GetSettingsForArea(AreaDefinition area)
	{
		return _settings.GetType().GetProperty(area.SettingName)?.GetValue(_settings) as RectangleSettings;
	}

	private void UpdateSettingsForArea(AreaDefinition area, RectangleSettings newSettings)
	{
		_settings.GetType().GetProperty(area.SettingName)?.SetValue(_settings, newSettings);
	}

	private void InitializeSettings()
	{
		base.StartPosition = FormStartPosition.Manual;
	}

	private void ShowArea_Click(object sender, EventArgs e)
	{
		if (!(sender is Label label))
		{
			return;
		}
		AreaDefinition areaDefinitionForLabel = GetAreaDefinitionForLabel(label);
		if (areaDefinitionForLabel != null)
		{
			RectangleSettings settingsForArea = GetSettingsForArea(areaDefinitionForLabel);
			if (settingsForArea != null)
			{
				Rectangle targetRect = new Rectangle(settingsForArea.CoordinateX, settingsForArea.CoordinateY, settingsForArea.Width, settingsForArea.Height);
				new RectangleOverlayForm(targetRect, areaDefinitionForLabel.DisplayName).Show();
			}
		}
	}

	private void BtnHide_Click(object sender, EventArgs e)
	{
		Hide();
	}

	private void SaveCoordinates_Click(object sender, EventArgs e)
	{
		if (sender is Button { Tag: AreaDefinition tag })
		{
			OpenSnipForm(tag);
		}
	}

	private void OpenSnipForm(AreaDefinition area)
	{
		List<Form> list = new List<Form>();
		try
		{
			foreach (Form openForm in Application.OpenForms)
			{
				if (openForm.Visible && openForm != this)
				{
					list.Add(openForm);
					openForm.Hide();
				}
			}
			Hide();
			using FullScreenSnipForm fullScreenSnipForm = new FullScreenSnipForm();
			if (fullScreenSnipForm.ShowDialog() == DialogResult.OK && !fullScreenSnipForm.SelectedArea.IsEmpty)
			{
				RectangleSettings settingsForArea = GetSettingsForArea(area);
				if (settingsForArea != null)
				{
					UpdateSetting(settingsForArea, fullScreenSnipForm.SelectedArea);
					UpdateLabel(area.Label, settingsForArea);
					UpdateSettingsForArea(area, settingsForArea);
				}
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show("Bölge seçilirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
		finally
		{
			Show();
			foreach (Form item in list)
			{
				try
				{
					item.Show();
					item.BringToFront();
				}
				catch
				{
				}
			}
		}
	}

	private void UpdateSetting(RectangleSettings setting, Rectangle area)
	{
		setting.CoordinateX = area.X;
		setting.CoordinateY = area.Y;
		setting.Width = area.Width;
		setting.Height = area.Height;
	}

	private void UpdateLabel(Label label, RectangleSettings setting)
	{
		label.InvokeIfRequired(delegate(Label l)
		{
			ApplyCoordinateText(l, setting.CoordinateX, setting.CoordinateY, setting.Width, setting.Height);
		});
	}

	private void LoadSetting(AreaDefinition area)
	{
		RectangleSettings settingsForArea = GetSettingsForArea(area);
		if (settingsForArea != null)
		{
			ApplyCoordinateText(area.Label, settingsForArea.CoordinateX, settingsForArea.CoordinateY, settingsForArea.Width, settingsForArea.Height);
		}
	}

	private static void ApplyCoordinateText(Label label, int x, int y, int width, int height)
	{
		if (width == 0 && height == 0)
		{
			label.Text = "Ayarlanmadı";
			label.ForeColor = Color.FromArgb(110, 115, 130);
		}
		else
		{
			label.Text = $"({x},{y})-({width}x{height})";
			label.ForeColor = Color.White;
		}
	}

	public Form GetForm()
	{
		return this;
	}

	public void GetHide()
	{
		Hide();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && components != null)
		{
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	private void InitializeComponent()
	{
		this.lblTitle = new System.Windows.Forms.Label();
		this.pnlContainer = new System.Windows.Forms.Panel();
		this.labelLeftBotMenu = new System.Windows.Forms.Label();
		this.buttonLeftBotMenu = new System.Windows.Forms.Button();
		this.labelParty = new System.Windows.Forms.Label();
		this.labelTown = new System.Windows.Forms.Label();
		this.labelMagicBag = new System.Windows.Forms.Label();
		this.buttonParty = new System.Windows.Forms.Button();
		this.buttonTown = new System.Windows.Forms.Button();
		this.labelAcceptPartyCoordinates = new System.Windows.Forms.Label();
		this.labelInventory = new System.Windows.Forms.Label();
		this.labelWeaponInventory = new System.Windows.Forms.Label();
		this.labelGenieStatus = new System.Windows.Forms.Label();
		this.labelPressOk = new System.Windows.Forms.Label();
		this.labelVIPKeyBoxButton = new System.Windows.Forms.Label();
		this.labelVIPKeySourceGrid = new System.Windows.Forms.Label();
		this.labelVIPKeyBoxOpenConfirm = new System.Windows.Forms.Label();
		this.labelVIPKeyBoxCloseButton = new System.Windows.Forms.Label();
		this.labelVIPKeyQuantityConfirm = new System.Windows.Forms.Label();
		this.labelVIPKeySlotsArea = new System.Windows.Forms.Label();
		this.buttonMagicBag = new System.Windows.Forms.Button();
		this.labelBuffLine = new System.Windows.Forms.Label();
		this.labelStopMacrosWhenGenieStoppedCoordinates = new System.Windows.Forms.Label();
		this.labelChatWindowCoordinates = new System.Windows.Forms.Label();
		this.buttonBuffLine = new System.Windows.Forms.Button();
		this.labelWeapons = new System.Windows.Forms.Label();
		this.buttonStopMacrosWhenGenieStopped = new System.Windows.Forms.Button();
		this.buttonInventory = new System.Windows.Forms.Button();
		this.buttonWeaponInventory = new System.Windows.Forms.Button();
		this.buttonGenieStatus = new System.Windows.Forms.Button();
		this.buttonPressOk = new System.Windows.Forms.Button();
		this.buttonVIPKeyBoxButton = new System.Windows.Forms.Button();
		this.buttonVIPKeySourceGrid = new System.Windows.Forms.Button();
		this.buttonVIPKeyBoxOpenConfirm = new System.Windows.Forms.Button();
		this.buttonVIPKeyBoxCloseButton = new System.Windows.Forms.Button();
		this.buttonVIPKeyQuantityConfirm = new System.Windows.Forms.Button();
		this.buttonVIPKeySlotsArea = new System.Windows.Forms.Button();
		this.buttonChatWindowReSaveCoordinates = new System.Windows.Forms.Button();
		this.buttonAcceptPartySaveCoordinates = new System.Windows.Forms.Button();
		this.buttonWeapons = new System.Windows.Forms.Button();
		this.buttonInfo = new System.Windows.Forms.Button();
		this.labelInfo = new System.Windows.Forms.Label();
		this.btnHide = new System.Windows.Forms.Button();
		this.pnlContainer.SuspendLayout();
		base.SuspendLayout();
		this.lblTitle.Dock = System.Windows.Forms.DockStyle.Top;
		this.lblTitle.Font = UI2.AppFonts.Header(15f);
		this.lblTitle.ForeColor = System.Drawing.Color.White;
		this.lblTitle.Location = new System.Drawing.Point(0, 0);
		this.lblTitle.Name = "lblTitle";
		this.lblTitle.Size = new System.Drawing.Size(650, 40);
		this.lblTitle.TabIndex = 0;
		this.lblTitle.Text = "EKRAN AYARLARI";
		this.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.pnlContainer.Controls.Add(this.labelLeftBotMenu);
		this.pnlContainer.Controls.Add(this.buttonLeftBotMenu);
		this.pnlContainer.Controls.Add(this.labelParty);
		this.pnlContainer.Controls.Add(this.labelTown);
		this.pnlContainer.Controls.Add(this.labelMagicBag);
		this.pnlContainer.Controls.Add(this.buttonParty);
		this.pnlContainer.Controls.Add(this.buttonTown);
		this.pnlContainer.Controls.Add(this.labelAcceptPartyCoordinates);
		this.pnlContainer.Controls.Add(this.labelInventory);
		this.pnlContainer.Controls.Add(this.labelWeaponInventory);
		this.pnlContainer.Controls.Add(this.labelGenieStatus);
		this.pnlContainer.Controls.Add(this.buttonGenieStatus);
		this.pnlContainer.Controls.Add(this.labelPressOk);
		this.pnlContainer.Controls.Add(this.buttonPressOk);
		this.pnlContainer.Controls.Add(this.labelVIPKeyBoxButton);
		this.pnlContainer.Controls.Add(this.buttonVIPKeyBoxButton);
		this.pnlContainer.Controls.Add(this.labelVIPKeySourceGrid);
		this.pnlContainer.Controls.Add(this.buttonVIPKeySourceGrid);
		this.pnlContainer.Controls.Add(this.labelVIPKeyBoxOpenConfirm);
		this.pnlContainer.Controls.Add(this.buttonVIPKeyBoxOpenConfirm);
		this.pnlContainer.Controls.Add(this.labelVIPKeyBoxCloseButton);
		this.pnlContainer.Controls.Add(this.buttonVIPKeyBoxCloseButton);
		this.pnlContainer.Controls.Add(this.labelVIPKeyQuantityConfirm);
		this.pnlContainer.Controls.Add(this.buttonVIPKeyQuantityConfirm);
		this.pnlContainer.Controls.Add(this.labelVIPKeySlotsArea);
		this.pnlContainer.Controls.Add(this.buttonVIPKeySlotsArea);
		this.pnlContainer.Controls.Add(this.buttonMagicBag);
		this.pnlContainer.Controls.Add(this.labelBuffLine);
		this.pnlContainer.Controls.Add(this.labelStopMacrosWhenGenieStoppedCoordinates);
		this.pnlContainer.Controls.Add(this.labelChatWindowCoordinates);
		this.pnlContainer.Controls.Add(this.buttonBuffLine);
		this.pnlContainer.Controls.Add(this.labelWeapons);
		this.pnlContainer.Controls.Add(this.buttonStopMacrosWhenGenieStopped);
		this.pnlContainer.Controls.Add(this.buttonInventory);
		this.pnlContainer.Controls.Add(this.buttonWeaponInventory);
		this.pnlContainer.Controls.Add(this.buttonChatWindowReSaveCoordinates);
		this.pnlContainer.Controls.Add(this.buttonAcceptPartySaveCoordinates);
		this.pnlContainer.Controls.Add(this.buttonWeapons);
		this.pnlContainer.Controls.Add(this.buttonInfo);
		this.pnlContainer.Controls.Add(this.labelInfo);
		this.pnlContainer.Dock = System.Windows.Forms.DockStyle.Fill;
		this.pnlContainer.Location = new System.Drawing.Point(0, 40);
		this.pnlContainer.Name = "pnlContainer";
		this.pnlContainer.Padding = new System.Windows.Forms.Padding(20);
		this.pnlContainer.Size = new System.Drawing.Size(650, 593);
		this.pnlContainer.TabIndex = 1;
		this.labelLeftBotMenu.AutoSize = true;
		this.labelLeftBotMenu.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelLeftBotMenu.ForeColor = System.Drawing.Color.White;
		this.labelLeftBotMenu.Location = new System.Drawing.Point(220, 307);
		this.labelLeftBotMenu.Name = "labelLeftBotMenu";
		this.labelLeftBotMenu.Size = new System.Drawing.Size(147, 17);
		this.labelLeftBotMenu.TabIndex = 25;
		this.labelLeftBotMenu.Text = "(0000,0000)-(0000,0000)";
		this.buttonLeftBotMenu.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonLeftBotMenu.Location = new System.Drawing.Point(20, 303);
		this.buttonLeftBotMenu.Name = "buttonLeftBotMenu";
		this.buttonLeftBotMenu.Size = new System.Drawing.Size(180, 28);
		this.buttonLeftBotMenu.TabIndex = 24;
		this.buttonLeftBotMenu.Text = "Left Bot Menu";
		this.buttonLeftBotMenu.UseVisualStyleBackColor = true;
		this.labelParty.AutoSize = true;
		this.labelParty.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelParty.ForeColor = System.Drawing.Color.White;
		this.labelParty.Location = new System.Drawing.Point(220, 248);
		this.labelParty.Name = "labelParty";
		this.labelParty.Size = new System.Drawing.Size(147, 17);
		this.labelParty.TabIndex = 23;
		this.labelParty.Text = "(0000,0000)-(0000,0000)";
		this.labelTown.AutoSize = true;
		this.labelTown.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelTown.ForeColor = System.Drawing.Color.White;
		this.labelTown.Location = new System.Drawing.Point(220, 219);
		this.labelTown.Name = "labelTown";
		this.labelTown.Size = new System.Drawing.Size(147, 17);
		this.labelTown.TabIndex = 21;
		this.labelTown.Text = "(0000,0000)-(0000,0000)";
		this.labelMagicBag.AutoSize = true;
		this.labelMagicBag.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelMagicBag.ForeColor = System.Drawing.Color.White;
		this.labelMagicBag.Location = new System.Drawing.Point(220, 132);
		this.labelMagicBag.Name = "labelMagicBag";
		this.labelMagicBag.Size = new System.Drawing.Size(147, 17);
		this.labelMagicBag.TabIndex = 20;
		this.labelMagicBag.Text = "(0000,0000)-(0000,0000)";
		this.buttonParty.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonParty.Location = new System.Drawing.Point(20, 244);
		this.buttonParty.Name = "buttonParty";
		this.buttonParty.Size = new System.Drawing.Size(180, 28);
		this.buttonParty.TabIndex = 9;
		this.buttonParty.Text = "Party";
		this.buttonParty.UseVisualStyleBackColor = true;
		this.buttonTown.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonTown.Location = new System.Drawing.Point(20, 215);
		this.buttonTown.Name = "buttonTown";
		this.buttonTown.Size = new System.Drawing.Size(180, 28);
		this.buttonTown.TabIndex = 10;
		this.buttonTown.Text = "Town";
		this.buttonTown.UseVisualStyleBackColor = true;
		this.labelAcceptPartyCoordinates.AutoSize = true;
		this.labelAcceptPartyCoordinates.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelAcceptPartyCoordinates.ForeColor = System.Drawing.Color.White;
		this.labelAcceptPartyCoordinates.Location = new System.Drawing.Point(220, 45);
		this.labelAcceptPartyCoordinates.Name = "labelAcceptPartyCoordinates";
		this.labelAcceptPartyCoordinates.Size = new System.Drawing.Size(147, 17);
		this.labelAcceptPartyCoordinates.TabIndex = 19;
		this.labelAcceptPartyCoordinates.Text = "(0000,0000)-(0000,0000)";
		this.labelInventory.AutoSize = true;
		this.labelInventory.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelInventory.ForeColor = System.Drawing.Color.White;
		this.labelInventory.Location = new System.Drawing.Point(220, 103);
		this.labelInventory.Name = "labelInventory";
		this.labelInventory.Size = new System.Drawing.Size(147, 17);
		this.labelInventory.TabIndex = 18;
		this.labelInventory.Text = "(0000,0000)-(0000,0000)";
		this.labelWeaponInventory.AutoSize = true;
		this.labelWeaponInventory.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelWeaponInventory.ForeColor = System.Drawing.Color.White;
		this.labelWeaponInventory.Location = new System.Drawing.Point(220, 336);
		this.labelWeaponInventory.Name = "labelWeaponInventory";
		this.labelWeaponInventory.Size = new System.Drawing.Size(147, 17);
		this.labelWeaponInventory.TabIndex = 21;
		this.labelWeaponInventory.Text = "(0000,0000)-(0000,0000)";
		this.labelGenieStatus.AutoSize = true;
		this.labelGenieStatus.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelGenieStatus.ForeColor = System.Drawing.Color.White;
		this.labelGenieStatus.Location = new System.Drawing.Point(220, 365);
		this.labelGenieStatus.Name = "labelGenieStatus";
		this.labelGenieStatus.Size = new System.Drawing.Size(147, 17);
		this.labelGenieStatus.TabIndex = 22;
		this.labelGenieStatus.Text = "(0000,0000)-(0000,0000)";
		this.labelPressOk.AutoSize = true;
		this.labelPressOk.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelPressOk.ForeColor = System.Drawing.Color.White;
		this.labelPressOk.Location = new System.Drawing.Point(220, 394);
		this.labelPressOk.Name = "labelPressOk";
		this.labelPressOk.Size = new System.Drawing.Size(147, 17);
		this.labelPressOk.TabIndex = 24;
		this.labelPressOk.Text = "(0000,0000)-(0000,0000)";
		this.labelVIPKeyBoxButton.AutoSize = true;
		this.labelVIPKeyBoxButton.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelVIPKeyBoxButton.ForeColor = System.Drawing.Color.White;
		this.labelVIPKeyBoxButton.Location = new System.Drawing.Point(220, 423);
		this.labelVIPKeyBoxButton.Name = "labelVIPKeyBoxButton";
		this.labelVIPKeyBoxButton.Size = new System.Drawing.Size(147, 17);
		this.labelVIPKeyBoxButton.TabIndex = 26;
		this.labelVIPKeyBoxButton.Text = "(0000,0000)-(0000,0000)";
		this.labelVIPKeySourceGrid.AutoSize = true;
		this.labelVIPKeySourceGrid.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelVIPKeySourceGrid.ForeColor = System.Drawing.Color.White;
		this.labelVIPKeySourceGrid.Location = new System.Drawing.Point(220, 452);
		this.labelVIPKeySourceGrid.Name = "labelVIPKeySourceGrid";
		this.labelVIPKeySourceGrid.Size = new System.Drawing.Size(147, 17);
		this.labelVIPKeySourceGrid.TabIndex = 28;
		this.labelVIPKeySourceGrid.Text = "(0000,0000)-(0000,0000)";
		this.labelVIPKeyBoxOpenConfirm.AutoSize = true;
		this.labelVIPKeyBoxOpenConfirm.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelVIPKeyBoxOpenConfirm.ForeColor = System.Drawing.Color.White;
		this.labelVIPKeyBoxOpenConfirm.Location = new System.Drawing.Point(220, 481);
		this.labelVIPKeyBoxOpenConfirm.Name = "labelVIPKeyBoxOpenConfirm";
		this.labelVIPKeyBoxOpenConfirm.Size = new System.Drawing.Size(147, 17);
		this.labelVIPKeyBoxOpenConfirm.TabIndex = 30;
		this.labelVIPKeyBoxOpenConfirm.Text = "(0000,0000)-(0000,0000)";
		this.labelVIPKeyBoxCloseButton.AutoSize = true;
		this.labelVIPKeyBoxCloseButton.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelVIPKeyBoxCloseButton.ForeColor = System.Drawing.Color.White;
		this.labelVIPKeyBoxCloseButton.Location = new System.Drawing.Point(220, 510);
		this.labelVIPKeyBoxCloseButton.Name = "labelVIPKeyBoxCloseButton";
		this.labelVIPKeyBoxCloseButton.Size = new System.Drawing.Size(147, 17);
		this.labelVIPKeyBoxCloseButton.TabIndex = 32;
		this.labelVIPKeyBoxCloseButton.Text = "(0000,0000)-(0000,0000)";
		this.labelVIPKeyQuantityConfirm.AutoSize = true;
		this.labelVIPKeyQuantityConfirm.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelVIPKeyQuantityConfirm.ForeColor = System.Drawing.Color.White;
		this.labelVIPKeyQuantityConfirm.Location = new System.Drawing.Point(220, 539);
		this.labelVIPKeyQuantityConfirm.Name = "labelVIPKeyQuantityConfirm";
		this.labelVIPKeyQuantityConfirm.Size = new System.Drawing.Size(147, 17);
		this.labelVIPKeyQuantityConfirm.TabIndex = 34;
		this.labelVIPKeyQuantityConfirm.Text = "(0000,0000)-(0000,0000)";
		this.labelVIPKeySlotsArea.AutoSize = true;
		this.labelVIPKeySlotsArea.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelVIPKeySlotsArea.ForeColor = System.Drawing.Color.White;
		this.labelVIPKeySlotsArea.Location = new System.Drawing.Point(220, 568);
		this.labelVIPKeySlotsArea.Name = "labelVIPKeySlotsArea";
		this.labelVIPKeySlotsArea.Size = new System.Drawing.Size(147, 17);
		this.labelVIPKeySlotsArea.TabIndex = 36;
		this.labelVIPKeySlotsArea.Text = "(0000,0000)-(0000,0000)";
		this.buttonMagicBag.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonMagicBag.Location = new System.Drawing.Point(20, 128);
		this.buttonMagicBag.Name = "buttonMagicBag";
		this.buttonMagicBag.Size = new System.Drawing.Size(180, 28);
		this.buttonMagicBag.TabIndex = 12;
		this.buttonMagicBag.Text = "Magic Bag";
		this.buttonMagicBag.UseVisualStyleBackColor = true;
		this.labelBuffLine.AutoSize = true;
		this.labelBuffLine.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelBuffLine.ForeColor = System.Drawing.Color.White;
		this.labelBuffLine.Location = new System.Drawing.Point(220, 190);
		this.labelBuffLine.Name = "labelBuffLine";
		this.labelBuffLine.Size = new System.Drawing.Size(147, 17);
		this.labelBuffLine.TabIndex = 16;
		this.labelBuffLine.Text = "(0000,0000)-(0000,0000)";
		this.labelStopMacrosWhenGenieStoppedCoordinates.AutoSize = true;
		this.labelStopMacrosWhenGenieStoppedCoordinates.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelStopMacrosWhenGenieStoppedCoordinates.ForeColor = System.Drawing.Color.White;
		this.labelStopMacrosWhenGenieStoppedCoordinates.Location = new System.Drawing.Point(220, 16);
		this.labelStopMacrosWhenGenieStoppedCoordinates.Name = "labelStopMacrosWhenGenieStoppedCoordinates";
		this.labelStopMacrosWhenGenieStoppedCoordinates.Size = new System.Drawing.Size(147, 17);
		this.labelStopMacrosWhenGenieStoppedCoordinates.TabIndex = 17;
		this.labelStopMacrosWhenGenieStoppedCoordinates.Text = "(0000,0000)-(0000,0000)";
		this.labelChatWindowCoordinates.AutoSize = true;
		this.labelChatWindowCoordinates.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelChatWindowCoordinates.ForeColor = System.Drawing.Color.White;
		this.labelChatWindowCoordinates.Location = new System.Drawing.Point(220, 161);
		this.labelChatWindowCoordinates.Name = "labelChatWindowCoordinates";
		this.labelChatWindowCoordinates.Size = new System.Drawing.Size(147, 17);
		this.labelChatWindowCoordinates.TabIndex = 22;
		this.labelChatWindowCoordinates.Text = "(0000,0000)-(0000,0000)";
		this.buttonBuffLine.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonBuffLine.Location = new System.Drawing.Point(20, 186);
		this.buttonBuffLine.Name = "buttonBuffLine";
		this.buttonBuffLine.Size = new System.Drawing.Size(180, 28);
		this.buttonBuffLine.TabIndex = 14;
		this.buttonBuffLine.Text = "Buff Line";
		this.buttonBuffLine.UseVisualStyleBackColor = true;
		this.labelWeapons.AutoSize = true;
		this.labelWeapons.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelWeapons.ForeColor = System.Drawing.Color.White;
		this.labelWeapons.Location = new System.Drawing.Point(220, 74);
		this.labelWeapons.Name = "labelWeapons";
		this.labelWeapons.Size = new System.Drawing.Size(147, 17);
		this.labelWeapons.TabIndex = 15;
		this.labelWeapons.Text = "(0000,0000)-(0000,0000)";
		this.buttonStopMacrosWhenGenieStopped.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonStopMacrosWhenGenieStopped.Location = new System.Drawing.Point(20, 12);
		this.buttonStopMacrosWhenGenieStopped.Name = "buttonStopMacrosWhenGenieStopped";
		this.buttonStopMacrosWhenGenieStopped.Size = new System.Drawing.Size(180, 28);
		this.buttonStopMacrosWhenGenieStopped.TabIndex = 11;
		this.buttonStopMacrosWhenGenieStopped.Text = "Genie";
		this.buttonStopMacrosWhenGenieStopped.UseVisualStyleBackColor = true;
		this.buttonInventory.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonInventory.Location = new System.Drawing.Point(20, 99);
		this.buttonInventory.Name = "buttonInventory";
		this.buttonInventory.Size = new System.Drawing.Size(180, 28);
		this.buttonInventory.TabIndex = 8;
		this.buttonInventory.Text = "Inventory";
		this.buttonWeaponInventory.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonWeaponInventory.Location = new System.Drawing.Point(20, 332);
		this.buttonWeaponInventory.Name = "buttonWeaponInventory";
		this.buttonWeaponInventory.Size = new System.Drawing.Size(180, 28);
		this.buttonWeaponInventory.TabIndex = 11;
		this.buttonWeaponInventory.Text = "Silah Envanteri";
		this.buttonGenieStatus.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonGenieStatus.Location = new System.Drawing.Point(20, 361);
		this.buttonGenieStatus.Name = "buttonGenieStatus";
		this.buttonGenieStatus.Size = new System.Drawing.Size(180, 28);
		this.buttonGenieStatus.TabIndex = 23;
		this.buttonGenieStatus.Text = "Genie Aktif İkonu";
		this.buttonGenieStatus.UseVisualStyleBackColor = true;
		this.buttonPressOk.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonPressOk.Location = new System.Drawing.Point(20, 390);
		this.buttonPressOk.Name = "buttonPressOk";
		this.buttonPressOk.Size = new System.Drawing.Size(180, 28);
		this.buttonPressOk.TabIndex = 25;
		this.buttonPressOk.Text = "Ölüm Onayı (Press OK)";
		this.buttonPressOk.UseVisualStyleBackColor = true;
		this.buttonVIPKeyBoxButton.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonVIPKeyBoxButton.Location = new System.Drawing.Point(20, 419);
		this.buttonVIPKeyBoxButton.Name = "buttonVIPKeyBoxButton";
		this.buttonVIPKeyBoxButton.Size = new System.Drawing.Size(180, 28);
		this.buttonVIPKeyBoxButton.TabIndex = 27;
		this.buttonVIPKeyBoxButton.Text = "VIP Key Kutu Butonu";
		this.buttonVIPKeyBoxButton.UseVisualStyleBackColor = true;
		this.buttonVIPKeySourceGrid.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonVIPKeySourceGrid.Location = new System.Drawing.Point(20, 448);
		this.buttonVIPKeySourceGrid.Name = "buttonVIPKeySourceGrid";
		this.buttonVIPKeySourceGrid.Size = new System.Drawing.Size(180, 28);
		this.buttonVIPKeySourceGrid.TabIndex = 29;
		this.buttonVIPKeySourceGrid.Text = "VIP Key Kaynak Izgara";
		this.buttonVIPKeySourceGrid.UseVisualStyleBackColor = true;
		this.buttonVIPKeyBoxOpenConfirm.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonVIPKeyBoxOpenConfirm.Location = new System.Drawing.Point(20, 477);
		this.buttonVIPKeyBoxOpenConfirm.Name = "buttonVIPKeyBoxOpenConfirm";
		this.buttonVIPKeyBoxOpenConfirm.Size = new System.Drawing.Size(180, 28);
		this.buttonVIPKeyBoxOpenConfirm.TabIndex = 31;
		this.buttonVIPKeyBoxOpenConfirm.Text = "VIP Key Kutusu Açık Teyidi";
		this.buttonVIPKeyBoxOpenConfirm.UseVisualStyleBackColor = true;
		this.buttonVIPKeyBoxCloseButton.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonVIPKeyBoxCloseButton.Location = new System.Drawing.Point(20, 506);
		this.buttonVIPKeyBoxCloseButton.Name = "buttonVIPKeyBoxCloseButton";
		this.buttonVIPKeyBoxCloseButton.Size = new System.Drawing.Size(180, 28);
		this.buttonVIPKeyBoxCloseButton.TabIndex = 33;
		this.buttonVIPKeyBoxCloseButton.Text = "VIP Key Kutusu Kapat (X)";
		this.buttonVIPKeyBoxCloseButton.UseVisualStyleBackColor = true;
		this.buttonVIPKeyQuantityConfirm.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonVIPKeyQuantityConfirm.Location = new System.Drawing.Point(20, 535);
		this.buttonVIPKeyQuantityConfirm.Name = "buttonVIPKeyQuantityConfirm";
		this.buttonVIPKeyQuantityConfirm.Size = new System.Drawing.Size(180, 28);
		this.buttonVIPKeyQuantityConfirm.TabIndex = 35;
		this.buttonVIPKeyQuantityConfirm.Text = "VIP Key Adet Onayı (Tamam)";
		this.buttonVIPKeyQuantityConfirm.UseVisualStyleBackColor = true;
		this.buttonVIPKeySlotsArea.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonVIPKeySlotsArea.Location = new System.Drawing.Point(20, 564);
		this.buttonVIPKeySlotsArea.Name = "buttonVIPKeySlotsArea";
		this.buttonVIPKeySlotsArea.Size = new System.Drawing.Size(180, 28);
		this.buttonVIPKeySlotsArea.TabIndex = 37;
		this.buttonVIPKeySlotsArea.Text = "VIP Key Slot Alanı";
		this.buttonVIPKeySlotsArea.UseVisualStyleBackColor = true;
		this.buttonInventory.UseVisualStyleBackColor = true;
		this.buttonChatWindowReSaveCoordinates.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonChatWindowReSaveCoordinates.Location = new System.Drawing.Point(20, 157);
		this.buttonChatWindowReSaveCoordinates.Name = "buttonChatWindowReSaveCoordinates";
		this.buttonChatWindowReSaveCoordinates.Size = new System.Drawing.Size(180, 28);
		this.buttonChatWindowReSaveCoordinates.TabIndex = 7;
		this.buttonChatWindowReSaveCoordinates.Text = "Chat Penceresi";
		this.buttonChatWindowReSaveCoordinates.UseVisualStyleBackColor = true;
		this.buttonAcceptPartySaveCoordinates.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonAcceptPartySaveCoordinates.Location = new System.Drawing.Point(20, 41);
		this.buttonAcceptPartySaveCoordinates.Name = "buttonAcceptPartySaveCoordinates";
		this.buttonAcceptPartySaveCoordinates.Size = new System.Drawing.Size(180, 28);
		this.buttonAcceptPartySaveCoordinates.TabIndex = 13;
		this.buttonAcceptPartySaveCoordinates.Text = "Party Confirm";
		this.buttonAcceptPartySaveCoordinates.UseVisualStyleBackColor = true;
		this.buttonWeapons.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonWeapons.Location = new System.Drawing.Point(20, 70);
		this.buttonWeapons.Name = "buttonWeapons";
		this.buttonWeapons.Size = new System.Drawing.Size(180, 28);
		this.buttonWeapons.TabIndex = 6;
		this.buttonWeapons.Text = "Silah ve Armor";
		this.buttonWeapons.UseVisualStyleBackColor = true;
		this.buttonInfo.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.buttonInfo.Location = new System.Drawing.Point(20, 273);
		this.buttonInfo.Name = "buttonInfo";
		this.buttonInfo.Size = new System.Drawing.Size(180, 28);
		this.buttonInfo.TabIndex = 9;
		this.buttonInfo.Text = "Info";
		this.buttonInfo.UseVisualStyleBackColor = true;
		this.labelInfo.AutoSize = true;
		this.labelInfo.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		this.labelInfo.ForeColor = System.Drawing.Color.White;
		this.labelInfo.Location = new System.Drawing.Point(220, 277);
		this.labelInfo.Name = "labelInfo";
		this.labelInfo.Size = new System.Drawing.Size(147, 17);
		this.labelInfo.TabIndex = 23;
		this.labelInfo.Text = "(0000,0000)-(0000,0000)";
		this.btnHide.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
		this.btnHide.BackColor = System.Drawing.Color.FromArgb(60, 60, 80);
		this.btnHide.FlatAppearance.BorderSize = 0;
		this.btnHide.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.btnHide.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold);
		this.btnHide.ForeColor = System.Drawing.Color.White;
		this.btnHide.Location = new System.Drawing.Point(608, 4);
		this.btnHide.Name = "btnHide";
		this.btnHide.Size = new System.Drawing.Size(30, 30);
		this.btnHide.TabIndex = 0;
		this.btnHide.Text = "X";
		this.btnHide.UseVisualStyleBackColor = false;
		this.btnHide.Click += new System.EventHandler(BtnHide_Click);
		base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 17f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		this.BackColor = System.Drawing.Color.FromArgb(28, 32, 43);
		base.ClientSize = new System.Drawing.Size(650, 633);
		base.Controls.Add(this.btnHide);
		base.Controls.Add(this.pnlContainer);
		base.Controls.Add(this.lblTitle);
		this.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
		base.Name = "SettingsForm";
		this.Text = "SettingsForm";
		base.TopMost = true;
		this.pnlContainer.ResumeLayout(false);
		this.pnlContainer.PerformLayout();
		base.ResumeLayout(false);
	}
}
