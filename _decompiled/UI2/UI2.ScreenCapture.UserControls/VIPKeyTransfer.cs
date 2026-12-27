using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Scanix4;
using SettingsManager;
using SettingsManager.ScreenCapture;
using SimpleLogger;

namespace UI2.ScreenCapture.UserControls;

/// <summary>
/// On/off toggle for the VIP Key item transfer. Deliberately does NOT call
/// WorkflowEngine.StartAsync/StopAsync - this feature is not a WorkflowEngine-run workflow, it is
/// triggered directly off Scanix4.Services.InventoryFullSignal. This checkbox only persists the
/// flag that trigger checks before running, the same shape SnapNetReReRe's checkbox uses.
/// </summary>
public class VIPKeyTransfer : UserControl, IServiceControl
{
	private readonly SettingsManager.ScreenCapture.VIPKeyTransfer _settings;

	private readonly WorkflowEngine _workflowEngine;

	private readonly Logger _logger;

	private readonly Color _backgroundColor = Color.FromArgb(38, 38, 45);

	private readonly Color _surfaceColor = Color.FromArgb(48, 48, 55);

	private readonly Color _textPrimaryColor = Color.FromArgb(235, 235, 240);

	private readonly Color _successColor = Color.FromArgb(0, 153, 102);

	private readonly Color _errorColor = Color.FromArgb(200, 60, 60);

	private readonly Color _warningColor = Color.FromArgb(230, 165, 40);

	private IContainer components = null;

	private Label labelHeader;

	private Label labelStatus;

	private Panel groupBoxSettings;

	private CheckBox checkActive;

	private Label lblThreshold;

	private NumericUpDown numEmptySlotThreshold;

	private ToolTip toolTip;

	public bool IsActive => checkActive.Checked;

	public VIPKeyTransfer(WorkflowEngine workflowEngine)
	{
		InitializeComponent();
		_workflowEngine = workflowEngine ?? throw new ArgumentNullException("workflowEngine");
		_logger = Logger.Instance;
		_settings = Settings.Instance.ScreenCapture.VIPKeyTransfer;
		LoadSettings();
		SetupEventHandlers();
		// The trigger source can be switched off from a different panel after this one was last
		// looked at, which would leave the status line claiming a plain "Active". Recomputing it
		// whenever the panel is brought back up keeps the warning honest.
		base.VisibleChanged += delegate
		{
			if (base.Visible)
			{
				UpdateStatus();
			}
		};
	}

	private void LoadSettings()
	{
		try
		{
			checkActive.Checked = _settings.IsActive;
			numEmptySlotThreshold.Value = _settings.EmptySlotThreshold;
			UpdateStatus();
		}
		catch (Exception ex)
		{
			_logger.LogError("Error loading settings: " + ex.Message);
		}
	}

	/// <summary>
	/// This feature has no scanner of its own: it is triggered from
	/// InventortyActions.OnInventorySlotAlert, which only ever runs while the "Envanter Yuvası
	/// Uyarısı" (InventorySlotAlert) service is active. With that service off, this checkbox can
	/// sit on "Active" forever and nothing will ever happen - and, because the trigger code is
	/// never reached, not a single log line would be written to explain why. Surfaced in the
	/// status line rather than only in the log, since that is where an operator looks first.
	/// </summary>
	private static bool IsTriggerSourceActive()
	{
		return Settings.Instance.ScreenCapture.InventorySlotAlert.IsActive;
	}

	private void SetupEventHandlers()
	{
		checkActive.MouseEnter += delegate
		{
			UpdateButtonHover(checkActive, isHover: true);
		};
		checkActive.MouseLeave += delegate
		{
			UpdateButtonHover(checkActive, isHover: false);
		};
	}

	private void UpdateButtonHover(CheckBox button, bool isHover)
	{
		if (!button.Checked)
		{
			button.BackColor = (isHover ? Color.FromArgb(70, 70, 75) : Color.FromArgb(60, 60, 65));
		}
	}

	private void UpdateStatus()
	{
		if (base.InvokeRequired)
		{
			Invoke(UpdateStatus);
			return;
		}
		try
		{
			if (!checkActive.Checked)
			{
				labelStatus.Text = "● Inactive";
				labelStatus.ForeColor = _errorColor;
			}
			else if (!IsTriggerSourceActive())
			{
				labelStatus.Text = "● Active — \"Envanter Yuvası Uyarısı\" kapalı, tetiklenmez!";
				labelStatus.ForeColor = _warningColor;
			}
			else
			{
				labelStatus.Text = "● Active";
				labelStatus.ForeColor = _successColor;
			}
		}
		catch (Exception ex)
		{
			_logger.LogError("Error updating status: " + ex.Message);
		}
	}

	public void SaveSettings()
	{
		try
		{
			_settings.IsActive = checkActive.Checked;
			_settings.EmptySlotThreshold = (int)numEmptySlotThreshold.Value;
			_logger.LogDebug("VIPKeyTransfer settings saved");
		}
		catch (Exception ex)
		{
			_logger.LogError("Error saving settings: " + ex.Message);
		}
	}

	private void numEmptySlotThreshold_ValueChanged(object sender, EventArgs e)
	{
		try
		{
			_settings.EmptySlotThreshold = (int)numEmptySlotThreshold.Value;
			_logger.LogDebug($"VIP Key boş slot eşiği: {_settings.EmptySlotThreshold}");
		}
		catch (Exception ex)
		{
			_logger.LogError("Error changing EmptySlotThreshold: " + ex.Message);
		}
	}

	private void checkActive_CheckedChanged(object sender, EventArgs e)
	{
		try
		{
			UpdateStatus();
			_settings.IsActive = checkActive.Checked;
			_logger.LogInformation("VIPKeyTransfer " + (checkActive.Checked ? "enabled" : "disabled"));
			if (checkActive.Checked && !IsTriggerSourceActive())
			{
				_logger.LogWarning("VIP Key'e item atma açıldı ama \"Envanter Yuvası Uyarısı\" servisi kapalı - transfer o servisin taramasıyla tetiklendiği için bu haliyle hiç çalışmaz. Envanter Yuvası Uyarısı'nı da açın.");
			}
		}
		catch (Exception ex)
		{
			Exception ex2 = ex;
			_logger.LogError("Error changing service state: " + ex2.Message);
			if (base.InvokeRequired)
			{
				Invoke((MethodInvoker)delegate
				{
					checkActive.Checked = !checkActive.Checked;
				});
			}
			else
			{
				checkActive.Checked = !checkActive.Checked;
			}
		}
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
		this.components = new System.ComponentModel.Container();
		this.labelHeader = new System.Windows.Forms.Label();
		this.labelStatus = new System.Windows.Forms.Label();
		this.groupBoxSettings = new System.Windows.Forms.Panel();
		this.checkActive = new System.Windows.Forms.CheckBox();
		this.numEmptySlotThreshold = new System.Windows.Forms.NumericUpDown();
		this.lblThreshold = new System.Windows.Forms.Label();
		this.toolTip = new System.Windows.Forms.ToolTip(this.components);
		this.groupBoxSettings.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)this.numEmptySlotThreshold).BeginInit();
		base.SuspendLayout();
		this.labelHeader.BackColor = System.Drawing.Color.FromArgb(38, 38, 45);
		this.labelHeader.Dock = System.Windows.Forms.DockStyle.Top;
		this.labelHeader.Font = UI2.AppFonts.Header(13f);
		this.labelHeader.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.labelHeader.Location = new System.Drawing.Point(0, 0);
		this.labelHeader.Name = "labelHeader";
		this.labelHeader.Size = new System.Drawing.Size(380, 30);
		this.labelHeader.TabIndex = 0;
		this.labelHeader.Text = "VIP KEY'E ITEM AT";
		this.labelHeader.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.labelStatus.BackColor = System.Drawing.Color.FromArgb(38, 38, 45);
		this.labelStatus.Dock = System.Windows.Forms.DockStyle.Top;
		this.labelStatus.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold);
		this.labelStatus.ForeColor = System.Drawing.Color.FromArgb(200, 60, 60);
		this.labelStatus.Location = new System.Drawing.Point(0, 30);
		this.labelStatus.Name = "labelStatus";
		this.labelStatus.Size = new System.Drawing.Size(380, 20);
		this.labelStatus.TabIndex = 1;
		this.labelStatus.Text = "● Inactive";
		this.labelStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.groupBoxSettings.BackColor = System.Drawing.Color.FromArgb(48, 48, 55);
		this.groupBoxSettings.Controls.Add(this.numEmptySlotThreshold);
		this.groupBoxSettings.Controls.Add(this.lblThreshold);
		this.groupBoxSettings.Controls.Add(this.checkActive);
		this.groupBoxSettings.Dock = System.Windows.Forms.DockStyle.Fill;
		this.groupBoxSettings.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold);
		this.groupBoxSettings.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.groupBoxSettings.Location = new System.Drawing.Point(0, 50);
		this.groupBoxSettings.Name = "groupBoxSettings";
		this.groupBoxSettings.Padding = new System.Windows.Forms.Padding(10);
		this.groupBoxSettings.Size = new System.Drawing.Size(380, 150);
		this.groupBoxSettings.TabIndex = 2;
		this.checkActive.Appearance = System.Windows.Forms.Appearance.Button;
		this.checkActive.BackColor = System.Drawing.Color.FromArgb(60, 60, 65);
		this.checkActive.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(80, 80, 85);
		this.checkActive.FlatAppearance.CheckedBackColor = System.Drawing.Color.FromArgb(0, 153, 102);
		this.checkActive.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.checkActive.Font = new System.Drawing.Font("Segoe UI", 8f);
		this.checkActive.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.checkActive.Location = new System.Drawing.Point(20, 25);
		this.checkActive.Name = "checkActive";
		this.checkActive.Size = new System.Drawing.Size(200, 30);
		this.checkActive.TabIndex = 0;
		this.checkActive.Text = "Enable";
		this.checkActive.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.toolTip.SetToolTip(this.checkActive, "Envanter dolduğunda VIP Key'e otomatik item at");
		this.checkActive.UseVisualStyleBackColor = false;
		this.checkActive.CheckedChanged += new System.EventHandler(checkActive_CheckedChanged);
		this.lblThreshold.AutoSize = true;
		this.lblThreshold.Font = new System.Drawing.Font("Segoe UI", 8f);
		this.lblThreshold.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.lblThreshold.Location = new System.Drawing.Point(20, 63);
		this.lblThreshold.Name = "lblThreshold";
		this.lblThreshold.Size = new System.Drawing.Size(150, 15);
		this.lblThreshold.TabIndex = 1;
		this.lblThreshold.Text = "Boş Slot Eşiği:";
		this.numEmptySlotThreshold.BackColor = System.Drawing.Color.FromArgb(60, 60, 65);
		this.numEmptySlotThreshold.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.numEmptySlotThreshold.Location = new System.Drawing.Point(180, 60);
		this.numEmptySlotThreshold.Minimum = new decimal(new int[4] { 0, 0, 0, 0 });
		this.numEmptySlotThreshold.Maximum = new decimal(new int[4] { 30, 0, 0, 0 });
		this.numEmptySlotThreshold.Name = "numEmptySlotThreshold";
		this.numEmptySlotThreshold.Size = new System.Drawing.Size(80, 23);
		this.numEmptySlotThreshold.TabIndex = 2;
		this.numEmptySlotThreshold.Value = new decimal(new int[4] { 3, 0, 0, 0 });
		this.toolTip.SetToolTip(this.numEmptySlotThreshold, "Envanterde bu kadar (veya daha az) boş slot kaldığında VIP Key transferi tetiklenir - Envanter Yuvası Uyarısı'nın kendi eşiğinden bağımsızdır.");
		this.numEmptySlotThreshold.ValueChanged += new System.EventHandler(numEmptySlotThreshold_ValueChanged);
		this.toolTip.BackColor = System.Drawing.Color.FromArgb(48, 48, 55);
		this.toolTip.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		this.BackColor = System.Drawing.Color.FromArgb(38, 38, 45);
		base.Controls.Add(this.groupBoxSettings);
		base.Controls.Add(this.labelStatus);
		base.Controls.Add(this.labelHeader);
		this.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		base.Name = "VIPKeyTransfer";
		base.Size = new System.Drawing.Size(380, 200);
		this.groupBoxSettings.ResumeLayout(false);
		this.groupBoxSettings.PerformLayout();
		((System.ComponentModel.ISupportInitialize)this.numEmptySlotThreshold).EndInit();
		base.ResumeLayout(false);
	}
}
