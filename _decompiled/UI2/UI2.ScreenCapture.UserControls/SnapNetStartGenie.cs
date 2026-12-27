using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Scanix4;
using SettingsManager;
using SettingsManager.ScreenCapture;
using SimpleLogger;

namespace UI2.ScreenCapture.UserControls;

public class SnapNetStartGenie : UserControl, IServiceControl
{
	private readonly StartGenie _settings;

	private readonly WorkflowEngine _workflowEngine;

	private readonly Logger _logger;

	private readonly Color _backgroundColor = Color.FromArgb(38, 38, 45);

	private readonly Color _surfaceColor = Color.FromArgb(48, 48, 55);

	private readonly Color _textPrimaryColor = Color.FromArgb(235, 235, 240);

	private readonly Color _successColor = Color.FromArgb(0, 153, 102);

	private readonly Color _errorColor = Color.FromArgb(200, 60, 60);

	private IContainer components = null;

	private Label labelHeader;

	private Label labelStatus;

	private CheckBox checkActive;

	private Label lblStartup;

	private NumericUpDown numStartup;

	private ToolTip toolTip;

	public bool IsActive => checkActive.Checked;

	public SnapNetStartGenie(WorkflowEngine workflowEngine)
	{
		InitializeComponent();
		_workflowEngine = workflowEngine ?? throw new ArgumentNullException("workflowEngine");
		_logger = Logger.Instance;
		_settings = Settings.Instance.ScreenCapture.StartGenie;
		LoadSettings();
		SetupEventHandlers();
	}

	private void LoadSettings()
	{
		try
		{
			checkActive.Checked = _settings.IsActive;
			// Clamp rather than assign blind: a value stored before this setting existed, or hand
			// edited in the database, would otherwise throw out of the NumericUpDown's range and
			// take the whole control down with it (the catch below would swallow it and the panel
			// would come up half-initialised).
			numStartup.Value = Math.Max(numStartup.Minimum, Math.Min(numStartup.Maximum, _settings.StartupSeconds));
			UpdateStatus();
		}
		catch (Exception ex)
		{
			_logger.LogError("Error loading settings: " + ex.Message);
		}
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
			labelStatus.Text = (checkActive.Checked ? "● Active" : "● Inactive");
			labelStatus.ForeColor = (checkActive.Checked ? _successColor : _errorColor);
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
			_settings.StartupSeconds = (int)numStartup.Value;
			_logger.LogDebug("SnapNetStartGenie settings saved");
		}
		catch (Exception ex)
		{
			_logger.LogError("Error saving settings: " + ex.Message);
		}
	}

	private async void checkActive_CheckedChanged(object sender, EventArgs e)
	{
		try
		{
			UpdateStatus();
			if (checkActive.Checked)
			{
				_logger.LogInformation("SnapNetStartGenie service started");
			}
			else
			{
				_logger.LogInformation("SnapNetStartGenie service stopped");
			}
			_settings.IsActive = checkActive.Checked;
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

	private void numStartup_ValueChanged(object sender, EventArgs e)
	{
		try
		{
			_settings.StartupSeconds = (int)numStartup.Value;
			_logger.LogInformation($"Genie açılma süresi: {_settings.StartupSeconds} sn" + ((_settings.StartupSeconds == 0) ? " (kapalı - açılış beklenmez)" : string.Empty));
		}
		catch (Exception ex)
		{
			_logger.LogError("Error changing StartupSeconds: " + ex.Message);
		}
	}

	private void InitializeComponent()
	{
		this.components = new System.ComponentModel.Container();
		this.labelHeader = new System.Windows.Forms.Label();
		this.labelStatus = new System.Windows.Forms.Label();
		this.checkActive = new System.Windows.Forms.CheckBox();
		this.lblStartup = new System.Windows.Forms.Label();
		this.numStartup = new System.Windows.Forms.NumericUpDown();
		this.toolTip = new System.Windows.Forms.ToolTip(this.components);
		((System.ComponentModel.ISupportInitialize)this.numStartup).BeginInit();
		base.SuspendLayout();
		this.labelHeader.BackColor = System.Drawing.Color.FromArgb(38, 38, 45);
		this.labelHeader.Dock = System.Windows.Forms.DockStyle.Top;
		this.labelHeader.Font = UI2.AppFonts.Header(13f);
		this.labelHeader.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.labelHeader.Location = new System.Drawing.Point(0, 0);
		this.labelHeader.Name = "labelHeader";
		this.labelHeader.Size = new System.Drawing.Size(380, 30);
		this.labelHeader.TabIndex = 0;
		this.labelHeader.Text = "SNAP NET START GENIE";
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
		this.checkActive.Appearance = System.Windows.Forms.Appearance.Button;
		this.checkActive.BackColor = System.Drawing.Color.FromArgb(60, 60, 65);
		this.checkActive.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(80, 80, 85);
		this.checkActive.FlatAppearance.CheckedBackColor = System.Drawing.Color.FromArgb(0, 153, 102);
		this.checkActive.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
		this.checkActive.Font = new System.Drawing.Font("Segoe UI", 8f);
		this.checkActive.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.checkActive.Location = new System.Drawing.Point(20, 75);
		this.checkActive.Name = "checkActive";
		this.checkActive.Size = new System.Drawing.Size(200, 30);
		this.checkActive.TabIndex = 0;
		this.checkActive.Text = "Enable";
		this.checkActive.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.toolTip.SetToolTip(this.checkActive, "EVOX Start Genie izlemesini etkinleştirir");
		this.checkActive.UseVisualStyleBackColor = false;
		this.checkActive.CheckedChanged += new System.EventHandler(checkActive_CheckedChanged);
		this.lblStartup.AutoSize = true;
		this.lblStartup.Font = new System.Drawing.Font("Segoe UI", 8f);
		this.lblStartup.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.lblStartup.Location = new System.Drawing.Point(20, 118);
		this.lblStartup.Name = "lblStartup";
		this.lblStartup.Size = new System.Drawing.Size(170, 15);
		this.lblStartup.TabIndex = 2;
		this.lblStartup.Text = "Genie açılma süresi (sn):";
		this.numStartup.BackColor = System.Drawing.Color.FromArgb(60, 60, 65);
		this.numStartup.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		this.numStartup.Location = new System.Drawing.Point(200, 115);
		this.numStartup.Minimum = new decimal(new int[4] { 0, 0, 0, 0 });
		this.numStartup.Maximum = new decimal(new int[4] { 600, 0, 0, 0 });
		this.numStartup.Name = "numStartup";
		this.numStartup.Size = new System.Drawing.Size(70, 23);
		this.numStartup.TabIndex = 3;
		this.numStartup.Value = new decimal(new int[4] { 60, 0, 0, 0 });
		this.toolTip.SetToolTip(this.numStartup, "Butona basıldıktan sonra Genie'nin açılması bu kadar sürer. Açılış boyunca durum ikonu henüz yok, yani ekran \"Genie kapalı\" gösterir - ama buton aç/kapa olduğu için o sırada atılan ikinci tıklama açılışı İPTAL eder. Bu süre boyunca (artı algılama payı) tekrar tıklanmaz. 0 = beklemeden tekrar dene.");
		this.numStartup.ValueChanged += new System.EventHandler(numStartup_ValueChanged);
		this.toolTip.BackColor = System.Drawing.Color.FromArgb(48, 48, 55);
		this.toolTip.ForeColor = System.Drawing.Color.FromArgb(235, 235, 240);
		base.AutoScaleDimensions = new System.Drawing.SizeF(7f, 16f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		this.BackColor = System.Drawing.Color.FromArgb(38, 38, 45);
		base.Controls.Add(this.numStartup);
		base.Controls.Add(this.lblStartup);
		base.Controls.Add(this.checkActive);
		base.Controls.Add(this.labelStatus);
		base.Controls.Add(this.labelHeader);
		this.Font = new System.Drawing.Font("Segoe UI", 9.75f);
		base.Name = "SnapNetStartGenie";
		base.Size = new System.Drawing.Size(380, 200);
		((System.ComponentModel.ISupportInitialize)this.numStartup).EndInit();
		base.ResumeLayout(false);
		base.PerformLayout();
	}
}
