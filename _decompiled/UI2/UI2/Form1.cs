#define DEBUG
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using InputInterceptorNS;
using InputManager;
using SettingsManager;
using SimpleLogger;
using UI2.Macro;
using UI2.ScreenCapture;
using UI2.Services;

namespace UI2;

public class Form1 : Form
{
	private bool _isFormDragging;

	private Point _dragStartPoint;

	private Color _toolStripOriginalColor;

	private bool _isClosing;

	private bool _isControlKeyPressed;

	private readonly CancellationTokenSource _cancellationTokenSourceTpParty;

	private readonly Settings _settings = Settings.Instance;

	public readonly ScreenCaptureMainForm _screenCaptureMainForm;

	private readonly Macro2 _macroForm;

	private readonly Logs _logsForm;

	private readonly AttackService _attackService;

	private readonly SettingsForm _settingsForm;

	private readonly InputUtils _inputUtils;

	private readonly Logger _logger = Logger.Instance;

	private readonly ClientForm _clientForm;

	private readonly UI2.ScreenCapture.TemplateManagerForm _templateManagerForm;

	private ErrorToastForm _currentToast;

	private readonly KeyCommandManager _keyManager;

	private StatusDashboardForm _statusDashboardForm;

	private readonly FormManager _formManager;

	private IContainer components = null;

	private ToolStrip toolStrip1;

	private ToolStripButton toolStripButtonDrag;

	private ToolStripButton toolStripButtonClose;

	private ToolStripButton toolStripButtonApply;

	private ToolStripSeparator toolStripSeparatorApply;

	private ToolStripSeparator toolStripSeparator1;

	private ToolStripSeparator toolStripSeparator2;

	private ToolStripDropDownButton toolStripDropDownButtonForms;

	private ToolStripMenuItem toolStripButtonMacro;

	private ToolStripMenuItem toolStripSplitButton1;

	private ToolStripMenuItem seceneklerToolStripMenuItem;

	private ToolStripMenuItem ayarlarToolStripMenuItem;

	private ToolStripMenuItem toolStripButtonClient;

	private ToolStripMenuItem toolStripButtonLogs;

	private ToolStripMenuItem toolStripButtonTemplates;

	private ToolStripMenuItem toolStripButtonStatus;

	private ToolStripDropDownButton toolStripDropDownButtonTools;

	private ToolStripMenuItem toolStripMenuItemCheckForUpdates;

	private ToolStripMenuItem toolStripMenuItemShell;

	/// <summary>
	/// Yeni kabuk penceresi, açıkken. Form1 ile aynı anda görünmezler: kabuk açılınca bu çubuk
	/// gizlenir, kabuk küçültülünce geri gelir - ikisi aynı uygulamanın iki boyutu.
	/// </summary>
	private UI2.Shell.ShellWindow _shellWindow;

	/// <summary>
	/// Kabuğa ödünç verilen gerçek kontroller. Kabuk kapanırken bunlar ondan SÖKÜLMELİ:
	/// Form.Close() formu dispose ediyor ve dispose çocuk kontrolleri de yok ediyor. Sökülmezse
	/// kabuğu bir kez açıp kapatmak bütün servis ve makro panellerini kalıcı olarak imha eder -
	/// eski pencereler bir daha açılmaz, ObjectDisposedException atar.
	/// </summary>
	private readonly List<Control> _shellBorrowedControls = new List<Control>();

	/// <summary>
	/// Kabuğa gömülen eski pencerelerin barındırıcıları. Bunlar da kabuk kapanmadan ÖNCE
	/// serbest bırakılmalı: TopLevel = false kalmış bir forma Show() demek çalışmıyor, yani
	/// bırakılmazsa Menü'den o pencere bir daha açılamaz.
	/// </summary>
	private readonly List<UI2.Shell.ShellFormHost> _shellFormHosts = new List<UI2.Shell.ShellFormHost>();

	private Label lblVersion;

	private Label lblLicenseStatus;

	private System.Threading.Timer _licenseStatusTimer;

	public static Form1 Instance { get; private set; }

	public ToolStripItem ToolStripButtonClient => toolStripButtonClient;

	public Form1()
	{
		Instance = this;
		InitializeComponent();
		LoadFormPosition();
		_formManager = new FormManager(this);
		_logsForm = new Logs();
		_templateManagerForm = new UI2.ScreenCapture.TemplateManagerForm();
		_clientForm = new ClientForm();
		_inputUtils = new InputUtils(ShowMessage, OnKeyPress, OnMouseAction);
		_attackService = new AttackService(_inputUtils, _logsForm.GetLogInstance());
		_clientForm.AttackService = _attackService;
		_macroForm = new Macro2(_inputUtils);
		_settingsForm = new SettingsForm();
		_screenCaptureMainForm = new ScreenCaptureMainForm(_inputUtils, _logsForm, _attackService, _macroForm, this);
		_settingsForm.WorkflowEngine = _screenCaptureMainForm.WorkflowEngine;
		_macroForm.WorkflowEngine = _screenCaptureMainForm.WorkflowEngine;
		_templateManagerForm.WorkflowEngine = _screenCaptureMainForm.WorkflowEngine;
		_statusDashboardForm = new StatusDashboardForm(_screenCaptureMainForm);
		_formManager.RegisterForm("Macro", _macroForm.GetForm());
		_formManager.RegisterForm("ScreenCapture", _screenCaptureMainForm);
		_formManager.RegisterForm("Settings", _settingsForm.GetForm());
		_formManager.RegisterForm("Logs", _logsForm.GetForm());
		_formManager.RegisterForm("Templates", _templateManagerForm);
		_formManager.RegisterForm("Status", _statusDashboardForm);
		_formManager.RegisterForm("Client", _clientForm);
		_keyManager = new KeyCommandManager(_attackService, _inputUtils, _settings, _screenCaptureMainForm, this);
		_cancellationTokenSourceTpParty = new CancellationTokenSource();
		UpdateDB("UpdateDB.sql");
		base.TopMost = true;
		_logger.EntryLogged += OnLogEntryLogged;
		ApplyRoundedCorners();
		FixMenuTextColors();
		SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, value: true);
		Paint += Form1_Paint;
		LicenseCore.LicenseGate.StartPeriodicRecheck(delegate
		{
			this.InvokeIfRequired(delegate
			{
				MessageBox.Show(this, "Lisansınızın süresi doldu. Devam etmek için yeni bir lisans anahtarı girin.", "Lisans Süresi Doldu", MessageBoxButtons.OK, MessageBoxIcon.Hand);
				if (!LicenseCore.LicenseGate.EnsureLicensed("EVOX.Console"))
				{
					Environment.Exit(0);
				}
				UpdateLicenseStatusLabel();
			});
		});
		_licenseStatusTimer = new System.Threading.Timer(delegate
		{
			this.InvokeIfRequired(UpdateLicenseStatusLabel);
		}, null, 30000, 30000);
	}

	private void UpdateLicenseStatusLabel()
	{
		lblLicenseStatus.Text = LicenseCore.LicenseGate.GetStatusText();
		lblLicenseStatus.ForeColor = LicenseCore.LicenseGate.GetStatusColor();
		// Kabuk açıkken bu çubuk gizli, yani zamanlayıcının tazelediği etiketi kimse görmüyor;
		// aynı bilgiyi oraya da yaz, yoksa lisans sayacı kabukta donmuş görünür.
		_shellWindow?.SetLicense(LicenseCore.LicenseGate.GetRemainingText(), LicenseCore.LicenseGate.GetStatusColor());
	}

	private void toolStripMenuItemShell_Click(object sender, EventArgs e)
	{
		OpenShell();
	}

	/// <summary>
	/// Kabuğu açar ve bu çubuğu gizler. Kabuk kapatılırsa veya küçültülürse çubuk geri gelir -
	/// ikisinin birden gizli kalması uygulamayı görünmez ama çalışır halde bırakırdı ve
	/// mutex yüzünden ikinci kopya da açılamazdı.
	/// </summary>
	private void OpenShell()
	{
		try
		{
			if (_shellWindow != null && !_shellWindow.IsDisposed)
			{
				_shellWindow.Show();
				_shellWindow.BringToFront();
				Hide();
				return;
			}

			UI2.Shell.ShellWindow shell = new UI2.Shell.ShellWindow();
			// Çubuk zaten TopMost; kabuk onun büyük hali olduğuna göre aynı davranmalı. Aksi
			// halde tam ekran oyuna geçildiğinde kabuk arkada kaybolur ve operatör uygulamanın
			// kapandığını sanır. Araç çubuğundaki "Üstte" anahtarından kapatılabiliyor.
			shell.AlwaysOnTop = true;
			shell.VersionText = "v" + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
			shell.SetLicense(LicenseCore.LicenseGate.GetRemainingText(), LicenseCore.LicenseGate.GetStatusColor());
			shell.ApplyRequested += delegate
			{
				toolStripButtonApply_Click(null, EventArgs.Empty);
			};
			shell.CollapseRequested += delegate
			{
				// Gizlemek yerine kapatmak: gömülü pencereler kabuk gizliyken de gömülü
				// kalırdı ve çubuktaki Menü'den açılmaya çalışıldığında hiçbir şey olmazdı.
				// Kapatmak her şeyi serbest bırakıyor; kabuk zaten ucuza yeniden kuruluyor.
				ShowBar();
				shell.Close();
			};
			// FormClosing, FormClosed'dan farklı olarak dispose'dan ÖNCE çalışıyor - kontrolleri
			// kurtarmak için tek şans burası.
			shell.FormClosing += delegate
			{
				ReturnBorrowedControls();
			};
			shell.FormClosed += delegate
			{
				_shellWindow = null;
				ReclaimLegacyControls();
				// Uygulama zaten kapanıyorsa çubuğu geri getirme: kapanış sırası bozulur.
				if (!_isClosing)
				{
					ShowBar();
				}
			};
			_shellWindow = shell;
			// Sayfalardan ÖNCE: HideAllForms görünür her pencereyi gizliyor ve gömme işlemi
			// pencereleri görünür kılıyor - ters sırada kurulan sayfalar anında gizlenirdi.
			_formManager.HideAllForms();
			BuildShellPages(shell);
			shell.Show();
			Hide();
		}
		catch (Exception ex)
		{
			ShowError("Yeni arayüz açılamadı: " + ex.Message);
			ShowBar();
		}
	}

	/// <summary>
	/// Kabuğun sekmelerini doldurur. Ekran yakalama ve makro kontrolleri GERÇEK kontroller -
	/// yeniden üretilmiyor, mevcut pencerelerden alınıyor. İkinci bir örnek üretmek aynı ayara
	/// bağlı iki kopya demek olurdu ve kontroller ayarı yalnızca kurucuda okuduğu için biri
	/// değiştiğinde diğeri eski halinde kalırdı.
	///
	/// Henüz taşınmamış bölümler (Alanlar, Şablonlar, Durum, Loglar, Client) eski pencerelerini
	/// açan bir düğme gösteriyor: kabuk açılırken o pencereler gizlendiği için düğme olmasaydı
	/// kabuğa geçmek özellik kaybı olurdu.
	/// </summary>
	private void BuildShellPages(UI2.Shell.ShellWindow shell)
	{
		List<Control> services = new List<Control>();
		foreach (UI2.ScreenCapture.ServiceInfo service in _screenCaptureMainForm.Services)
		{
			if (service.Control is Control control)
			{
				services.Add(control);
			}
		}
		shell.AddPage("Ekran Yakalama", UI2.Shell.ShellPages.HostControls(services));

		List<Control> macros = new List<Control>(_macroForm.MacroControls.Values);
		shell.AddPage("Makro", UI2.Shell.ShellPages.HostControls(macros));

		_shellBorrowedControls.Clear();
		_shellBorrowedControls.AddRange(services);
		_shellBorrowedControls.AddRange(macros);

		AddFormPage(shell, "Alanlar", _settingsForm.GetForm());
		AddFormPage(shell, "Şablonlar", _templateManagerForm);
		AddFormPage(shell, "Durum", _statusDashboardForm);
		AddFormPage(shell, "Loglar", _logsForm.GetForm());
		AddFormPage(shell, "Client", _clientForm);
	}

	/// <summary>
	/// Eski bir pencereyi sekme olarak gömer. Pencere ödünç alınıyor, kopyalanmıyor - kabuk
	/// kapanırken <see cref="UI2.Shell.ShellFormHost.Release"/> ile geri veriliyor.
	/// </summary>
	private void AddFormPage(UI2.Shell.ShellWindow shell, string title, Form form)
	{
		if (form == null || form.IsDisposed)
		{
			_logger.LogWarning($"'{title}' sekmesi eklenemedi: pencere yok veya kapatılmış.");
			return;
		}
		UI2.Shell.ShellFormHost host = new UI2.Shell.ShellFormHost();
		host.Embed(form);
		_shellFormHosts.Add(host);
		shell.AddPage(title, host);
	}

	/// <summary>
	/// Ödünç verilen kontrolleri kabuktan söker. Sahiplik eski pencerelerde kalıyor; kabuk
	/// yalnızca gösteriyor. Kabuk dispose olmadan önce çağrılmazsa kontroller onunla birlikte
	/// yok olur.
	/// </summary>
	private void ReturnBorrowedControls()
	{
		foreach (Control control in _shellBorrowedControls)
		{
			try
			{
				if (control != null && !control.IsDisposed)
				{
					control.Parent?.Controls.Remove(control);
				}
			}
			catch (Exception ex)
			{
				_logger.LogWarning("Kontrol kabuktan sökülemedi: " + ex.Message);
			}
		}
		_shellBorrowedControls.Clear();

		foreach (UI2.Shell.ShellFormHost host in _shellFormHosts)
		{
			try
			{
				host.Release();
			}
			catch (Exception ex)
			{
				_logger.LogWarning("Pencere kabuktan sökülemedi: " + ex.Message);
			}
		}
		_shellFormHosts.Clear();
	}

	/// <summary>
	/// Kabuğun aldığı kontrolleri eski pencerelerine geri koyar. Kontroller taşınıyor,
	/// kopyalanmıyor; bu çağrılmazsa eski pencereler boş açılır.
	/// </summary>
	private void ReclaimLegacyControls()
	{
		try
		{
			_screenCaptureMainForm?.ReclaimSelectedControl();
			_macroForm?.ReclaimSelectedControl();
		}
		catch (Exception ex)
		{
			_logger.LogWarning("Kontroller eski pencerelere geri alınamadı: " + ex.Message);
		}
	}

	/// <summary>Küçük çubuğu geri getirir ve her zaman üstte olmasını yeniden dayatır.</summary>
	private void ShowBar()
	{
		if (_isClosing || IsDisposed)
		{
			return;
		}
		Show();
		// TopMost'u kapatıp açmak, pencere başka bir uygulamanın arkasına düşmüşken onu
		// gerçekten öne getiren tek güvenilir yol - Form1_Shown da aynı şeyi yapıyor.
		TopMost = false;
		TopMost = true;
		BringToFront();
	}

	private void Form1_Paint(object sender, PaintEventArgs e)
	{
		e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
		Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
		using System.Drawing.Drawing2D.GraphicsPath borderPath = CreateRoundedPath(rect, 9);
		using Pen accentPen = new Pen(Color.FromArgb(90, 190, 210), 1.5f);
		e.Graphics.DrawPath(accentPen, borderPath);
	}

	private static System.Drawing.Drawing2D.GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
	{
		System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
		int d = radius * 2;
		path.AddArc(rect.X, rect.Y, d, d, 180, 90);
		path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
		path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
		path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
		path.CloseFigure();
		return path;
	}

	private void FixMenuTextColors()
	{
		Color lightText = Color.FromArgb(220, 220, 225);
		void Recurse(ToolStripItemCollection items)
		{
			foreach (ToolStripItem item in items)
			{
				item.ForeColor = lightText;
				if (item is ToolStripDropDownItem dropDownItem)
				{
					Recurse(dropDownItem.DropDownItems);
				}
			}
		}
		Recurse(toolStrip1.Items);
	}

	private void ApplyRoundedCorners()
	{
		Rectangle rect = new Rectangle(0, 0, Width, Height);
		System.Drawing.Drawing2D.GraphicsPath path = CreateRoundedPath(rect, 10);
		Region = new Region(path);
	}

	private void OnLogEntryLogged(LogLevel level, string message)
	{
		this.InvokeIfRequired(delegate
		{
			if (_currentToast != null && _currentToast.IsUsable)
			{
				_currentToast.UpdateMessage(level, message);
				return;
			}
			_currentToast = new ErrorToastForm(level, message);
			_currentToast.Show();
		});
	}

	private void UpdateDB(string sqlFileName)
	{
		try
		{
			string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, sqlFileName);
			if (!File.Exists(path))
			{
				return;
			}
			string text = File.ReadAllText(path);
			string[] array = text.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries);
			string[] array2 = array;
			foreach (string text2 in array2)
			{
				string value = text2.Trim();
				if (!string.IsNullOrWhiteSpace(value))
				{
				}
			}
			File.Delete(path);
			ShowMessage("Veritabanı başarıyla güncellendi.");
		}
		catch (Exception ex)
		{
			ShowError("Veritabanı güncellenirken hata oluştu: " + ex.Message);
		}
	}

	private async void OnKeyPress(KeyStroke keyStroke)
	{
		// KeyState is a flags value: bit 0 is down(0)/up(1), while E0 and E1 are separate bits the
		// driver sets for "extended" keys. Comparing the whole value against KeyState.Down meant
		// any stroke carrying one of those bits was silently ignored - which is exactly what some
		// keyboards and virtual machines do for NumLock, so the login hotkey did nothing at all
		// there, with no message and nothing in the log to show a key had even been seen.
		bool isKeyDown = (keyStroke.State & KeyState.Up) == 0;
		if (isKeyDown)
		{
			if (keyStroke.Code == KeyCode.Control)
			{
				_isControlKeyPressed = true;
			}
			else
			{
				_keyManager.Execute(keyStroke.Code, _isControlKeyPressed);
			}
		}
		else if (keyStroke.Code == KeyCode.Control)
		{
			_isControlKeyPressed = false;
		}
	}

	/// <summary>
	/// Rebuilds the running task graph from current settings. Every task reads its search area
	/// and template path once, when it is built, so a redrawn region or a newly assigned image
	/// used to need the whole app closed and reopened before it took effect. This is on the main
	/// toolbar so it is reachable from wherever the change was just made.
	/// </summary>
	private bool _isApplyingChanges;

	private async void toolStripButtonApply_Click(object sender, EventArgs e)
	{
		// Guarded with a flag rather than Enabled: a disabled ToolStripButton draws its text in
		// the system's grey, which is unreadable on this dark toolbar - the button looked blank
		// for the whole time it was working.
		if (_isApplyingChanges)
		{
			return;
		}
		_isApplyingChanges = true;
		string originalText = toolStripButtonApply.Text;
		toolStripButtonApply.Text = "Uygulanıyor...";
		try
		{
			await (_screenCaptureMainForm?.WorkflowEngine?.ReloadTasksAsync() ?? Task.CompletedTask);
			// Reconnecting here too, since a dropped client is the other reason a change seems
			// not to have taken: the regions reload fine but nothing reaches the service.
			_clientForm?.ConnectIfNeeded();
			_logger.LogInformation("Değişiklikler çalışan bota uygulandı.");
		}
		catch (Exception ex)
		{
			ShowError("Değişiklikler uygulanırken hata oluştu: " + ex.Message);
		}
		finally
		{
			toolStripButtonApply.Text = originalText;
			_isApplyingChanges = false;
		}
	}

	private void toolStripButtonClose_Click(object sender, EventArgs e)
	{
		try
		{
			Environment.Exit(0);
		}
		catch (Exception ex)
		{
			ShowError("Uygulama kapatılırken hata oluştu: " + ex.Message);
		}
	}

	private void toolStripButtonDrag_MouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			_isFormDragging = true;
			_dragStartPoint = new Point(e.X, e.Y);
			Cursor = Cursors.SizeAll;
			_toolStripOriginalColor = toolStrip1.BackColor;
			toolStrip1.BackColor = Color.FromArgb(55, 90, 110);
		}
	}

	private void toolStripButtonDrag_MouseMove(object sender, MouseEventArgs e)
	{
		if (_isFormDragging)
		{
			Point point = PointToScreen(e.Location);
			base.Location = new Point(point.X - _dragStartPoint.X, point.Y - _dragStartPoint.Y);
		}
	}

	private void toolStripButtonDrag_MouseUp(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			_isFormDragging = false;
			Cursor = Cursors.Default;
			toolStrip1.BackColor = _toolStripOriginalColor;
			SaveFormPosition();
		}
	}

	public void CheckForUpdates()
	{
		toolStripButtonCheckForUpdates_Click(null, EventArgs.Empty);
	}

	private async void toolStripButtonCheckForUpdates_Click(object sender, EventArgs e)
	{
		try
		{
			UpdateInfo update = await UpdateChecker.CheckForUpdateAsync();
			if (update != null)
			{
				OfferUpdate(update);
			}
			else
			{
				ShowMessage("Güncelleme bulunamadı. En güncel sürümü kullanıyorsunuz.");
			}
		}
		catch (Exception ex)
		{
			Exception ex2 = ex;
			ShowError("Güncelleme kontrol hatası: " + ex2.Message);
		}
	}

	private void OfferUpdate(UpdateInfo update)
	{
		string message = $"Yeni sürüm bulundu: v{update.Version} (mevcut: v{UpdateChecker.CurrentVersion})\n\nŞimdi güncellensin mi?";
		DialogResult result = MessageBox.Show(this, message, "Güncelleme Mevcut", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
		if (result != DialogResult.Yes)
		{
			return;
		}
		if (string.IsNullOrEmpty(update.DownloadUrl))
		{
			ShowError("Güncelleme dosyası (update.zip) bulunamadı. Lütfen manuel indirin: " + update.HtmlUrl);
			return;
		}
		_ = DownloadAndInstallUpdateAsync(update.DownloadUrl);
	}

	private async Task DownloadAndInstallUpdateAsync(string downloadUrl)
	{
		try
		{
			string zipPath = await UpdateChecker.DownloadUpdateAsync(downloadUrl);
			StartUpdaterAsAdmin(zipPath);
			Environment.Exit(0);
		}
		catch (Exception ex)
		{
			ShowError("Güncelleme indirilemedi: " + ex.Message);
		}
	}

	private void StartUpdaterAsAdmin(string zipPath)
	{
		try
		{
			string fileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EVOX.Updater.exe");
			ProcessStartInfo startInfo = new ProcessStartInfo
			{
				FileName = fileName,
				Arguments = "\"" + zipPath + "\" \"EVOX.Console.exe\"",
				UseShellExecute = true,
				Verb = "runas"
			};
			Process.Start(startInfo);
		}
		catch (Exception ex)
		{
			ShowError("Updater başlatılamadı: " + ex.Message);
		}
	}

	private void toolStripButtonMacro_Click(object sender, EventArgs e)
	{
		_formManager.ToggleForm("Macro");
	}

	private void seceneklerToolStripMenuItem_Click(object sender, EventArgs e)
	{
		_formManager.ToggleForm("ScreenCapture");
	}

	private void toolStripButtonLogs_Click(object sender, EventArgs e)
	{
		_formManager.ToggleForm("Logs");
	}

	private void toolStripButtonTemplates_Click(object sender, EventArgs e)
	{
		_formManager.ToggleForm("Templates");
	}

	private void toolStripButtonStatus_Click(object sender, EventArgs e)
	{
		_formManager.ToggleForm("Status");
	}

	private void ayarlarToolStripMenuItem_Click(object sender, EventArgs e)
	{
		_formManager.ToggleForm("Settings");
	}

	private void toolStripButtonClient_Click(object sender, EventArgs e)
	{
		_formManager.ToggleForm("Client");
		toolStripButtonClient.BackColor = (_clientForm.IsConnected ? Color.LimeGreen : Color.Red);
	}

	private void Form1_Shown(object sender, EventArgs e)
	{
		base.TopMost = false;
		base.TopMost = true;
		WarnIfToolbarItemsOverflowed();
	}

	/// <summary>
	/// ToolStrip, sığmayan öğeyi sessizce taşma (») menüsüne atar - görünürde hiçbir şey
	/// değişmez, buton sadece yok olur. "↻ Uygula" tam bunu yaşadı: çubuk genişletilmeden
	/// eklendi, kimse fark etmedi ve ardından iki commit onun görünümünü düzeltmeye çalıştı.
	/// Burada ölçüm düzene girdikten SONRA bir kez bakılıyor, çünkü yerleşim ancak pencere
	/// gösterildikten sonra kesinleşiyor. Bir daha olursa logdan anlaşılsın.
	/// </summary>
	private void WarnIfToolbarItemsOverflowed()
	{
		try
		{
			foreach (ToolStripItem item in toolStrip1.Items)
			{
				if (item.Placement != ToolStripItemPlacement.Overflow || item is ToolStripSeparator)
				{
					continue;
				}
				_logger.LogWarning($"Araç çubuğuna sığmayan öğe taşma menüsüne düştü: \"{item.Text}\". "
					+ $"Çubuk {toolStrip1.DisplayRectangle.Width} px, öğeler daha geniş. "
					+ "Form1'de toolStrip1/lblVersion/lblLicenseStatus/ClientSize genişliklerini artırın.");
			}
		}
		catch (Exception ex)
		{
			// Teşhis amaçlı bir kontrol; kendisi uygulamayı düşürmesin.
			_logger.LogDebug("Araç çubuğu taşma kontrolü yapılamadı: " + ex.Message);
		}
	}

	private void Form1_FormClosing(object sender, FormClosingEventArgs e)
	{
		if (_isClosing)
		{
			return;
		}
		_isClosing = true;
		try
		{
			SaveFormPosition();
			_licenseStatusTimer?.Dispose();
			// Kabuk açık kalırsa mesaj döngüsü sürüyor ve süreç kapanmıyor: Form1 ana form
			// olduğu için Application.Run onun kapanmasıyla dönüyor, ama hâlâ görünür başka
			// bir pencere varsa süreç ayakta kalıyor.
			if (_shellWindow != null && !_shellWindow.IsDisposed)
			{
				// Close() kabuğun FormClosing'ini tetikliyor, o da kontrolleri söküyor; yine de
				// burada açıkça çağırmak, kabuk başka bir yolla kapandıysa güvenceyi koruyor.
				ReturnBorrowedControls();
				_shellWindow.Close();
				_shellWindow = null;
			}
			// Everything that drives input or touches the database has to stop HERE, while the
			// message loop is still alive and before Program's finally block disposes the
			// DbManagers. Only the TpParty token used to be cancelled, so the attack loops and
			// the screen-scan workflows carried on after the window was gone: still clicking with
			// no UI left to stop them, and still reading settings out of databases that were
			// being torn down underneath them - the likeliest reason the process sometimes never
			// exited at all, which is what left the macro running.
			_attackService?.StopAll();
			StopWorkflowEngine();
			_cancellationTokenSourceTpParty?.Cancel();
			_formManager.CloseAllForms();
			DisposeInputUtils();
		}
		catch (Exception ex)
		{
			Debug.WriteLine("Kapanma hatası: " + ex.Message);
		}
	}

	/// <summary>Stops the scan workflows, bounded so one stuck workflow cannot hang the close.</summary>
	private void StopWorkflowEngine()
	{
		try
		{
			var engine = _screenCaptureMainForm?.WorkflowEngine;
			if (engine != null)
			{
				// Off the UI thread on purpose: StopAllAsync may resume on the captured context,
				// and waiting for that from the UI thread itself would deadlock.
				Task.Run(() => engine.StopAllAsync()).Wait(TimeSpan.FromSeconds(3.0));
			}
		}
		catch
		{
		}
	}

	/// <summary>
	/// Releases the input driver hook. This was fire-and-forget, so the process could exit
	/// mid-dispose and leave the interception filter behind.
	/// </summary>
	private void DisposeInputUtils()
	{
		try
		{
			Task.Run(delegate
			{
				try
				{
					_inputUtils?.Dispose();
				}
				catch
				{
				}
			}).Wait(TimeSpan.FromSeconds(3.0));
		}
		catch
		{
		}
	}

	public void ShowMessage(string message)
	{
		this.InvokeIfRequired(delegate
		{
			MessageBox.Show(message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
		});
	}

	public void ShowError(string message)
	{
		this.InvokeIfRequired(delegate
		{
			MessageBox.Show(message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		});
	}

	public void OnMouseAction(MouseStroke mouseStroke)
	{
	}

	private void CloseAllForms()
	{
		CloseFormIfNotDisposed(_macroForm);
		CloseFormIfNotDisposed(_logsForm);
		CloseFormIfNotDisposed(_screenCaptureMainForm);
		CloseFormIfNotDisposed(_settingsForm);
		CloseFormIfNotDisposed(_clientForm);
		List<Form> list = new List<Form>(Application.OpenForms.Cast<Form>());
		foreach (Form item in list)
		{
			if (item is RectangleOverlayForm { IsDisposed: false } rectangleOverlayForm)
			{
				rectangleOverlayForm.Close();
			}
		}
	}

	private void CloseFormIfNotDisposed(Form form)
	{
		if (form != null && !form.IsDisposed)
		{
			form.Close();
		}
	}

	private void SaveFormPosition()
	{
		_settings.GeneralSettings.FormSettings.FormLocationX = base.Location.X;
		_settings.GeneralSettings.FormSettings.FormLocationY = base.Location.Y;
	}

	private void LoadFormPosition()
	{
		base.StartPosition = FormStartPosition.Manual;
		Point savedLocation = new Point(_settings.GeneralSettings.FormSettings.FormLocationX, _settings.GeneralSettings.FormSettings.FormLocationY);
		base.Location = IsLocationVisibleOnAnyScreen(savedLocation) ? savedLocation : GetSafeDefaultLocation();
	}

	private static bool IsLocationVisibleOnAnyScreen(Point location)
	{
		Rectangle testArea = new Rectangle(location, new Size(80, 80));
		foreach (Screen screen in Screen.AllScreens)
		{
			if (screen.WorkingArea.IntersectsWith(testArea))
			{
				return true;
			}
		}
		return false;
	}

	private static Point GetSafeDefaultLocation()
	{
		Rectangle workingArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 800, 600);
		return new Point(workingArea.Left + 20, workingArea.Top + 20);
	}

	private void ToggleFormVisibility(Form formToOpen, params Form[] otherForms)
	{
		foreach (Form form in otherForms)
		{
			if (form.Visible)
			{
				form.Hide();
			}
		}
		if (formToOpen.Visible)
		{
			formToOpen.Hide();
			return;
		}
		formToOpen.Location = CalculateAdjacentFormPosition(formToOpen);
		formToOpen.Show();
		formToOpen.BringToFront();
	}

	private Point CalculateAdjacentFormPosition(Form formToOpen)
	{
		Point point = PointToScreen(Point.Empty);
		int num = point.X;
		int num2 = point.Y + base.Height;
		Rectangle? rectangle = Screen.PrimaryScreen?.WorkingArea;
		if (rectangle.HasValue)
		{
			Rectangle value = rectangle.Value;
			if (num2 + formToOpen.Height > value.Bottom)
			{
				num2 = point.Y - formToOpen.Height;
			}
			num2 = Math.Max(value.Top, Math.Min(num2, value.Bottom - formToOpen.Height));
			num = Math.Max(value.Left, Math.Min(num, value.Right - formToOpen.Width));
		}
		return new Point(num, num2);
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
		System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(UI2.Form1));
		this.toolStrip1 = new System.Windows.Forms.ToolStrip();
		this.toolStripButtonDrag = new System.Windows.Forms.ToolStripButton();
		this.toolStripButtonClose = new System.Windows.Forms.ToolStripButton();
		this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
		this.toolStripDropDownButtonForms = new System.Windows.Forms.ToolStripDropDownButton();
		this.toolStripButtonMacro = new System.Windows.Forms.ToolStripMenuItem();
		this.toolStripSplitButton1 = new System.Windows.Forms.ToolStripMenuItem();
		this.seceneklerToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.ayarlarToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this.toolStripButtonClient = new System.Windows.Forms.ToolStripMenuItem();
		this.toolStripButtonLogs = new System.Windows.Forms.ToolStripMenuItem();
		this.toolStripButtonTemplates = new System.Windows.Forms.ToolStripMenuItem();
		this.toolStripButtonStatus = new System.Windows.Forms.ToolStripMenuItem();
		this.toolStripSeparator2 = new System.Windows.Forms.ToolStripSeparator();
		this.toolStripDropDownButtonTools = new System.Windows.Forms.ToolStripDropDownButton();
		this.toolStripMenuItemCheckForUpdates = new System.Windows.Forms.ToolStripMenuItem();
		this.toolStripMenuItemShell = new System.Windows.Forms.ToolStripMenuItem();
		this.lblVersion = new System.Windows.Forms.Label();
		this.toolStrip1.SuspendLayout();
		base.SuspendLayout();
		this.toolStrip1.AutoSize = false;
		this.toolStrip1.ShowItemToolTips = false;
		this.toolStrip1.BackColor = System.Drawing.Color.FromArgb(40, 40, 45);
		this.toolStrip1.Font = new System.Drawing.Font("Segoe UI", 8f);
		this.toolStrip1.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
		this.toolStrip1.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
		this.toolStripButtonApply = new System.Windows.Forms.ToolStripButton();
		this.toolStripSeparatorApply = new System.Windows.Forms.ToolStripSeparator();
		this.toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[8] { this.toolStripButtonDrag, this.toolStripButtonClose, this.toolStripSeparator1, this.toolStripDropDownButtonForms, this.toolStripSeparator2, this.toolStripDropDownButtonTools, this.toolStripSeparatorApply, this.toolStripButtonApply });
		this.toolStripButtonApply.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		// Explicit BackColor: left unset, a ToolStripButton falls back to the system Control
		// colour, which is near-white here and left the light text unreadable.
		this.toolStripButtonApply.BackColor = System.Drawing.Color.FromArgb(34, 94, 68);
		this.toolStripButtonApply.ForeColor = System.Drawing.Color.FromArgb(236, 248, 241);
		this.toolStripButtonApply.Font = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold);
		this.toolStripButtonApply.Margin = new System.Windows.Forms.Padding(4, 2, 4, 2);
		this.toolStripButtonApply.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
		this.toolStripButtonApply.Name = "toolStripButtonApply";
		this.toolStripButtonApply.Text = "↻ Uygula";
		this.toolStripButtonApply.ToolTipText = "Çizilen bölgeleri ve yüklenen şablonları çalışan bota uygula (uygulamayı kapatmaya gerek yok)";
		this.toolStripButtonApply.Click += new System.EventHandler(toolStripButtonApply_Click);
		this.toolStrip1.Location = new System.Drawing.Point(0, 0);
		this.toolStrip1.Name = "toolStrip1";
		this.toolStrip1.RenderMode = System.Windows.Forms.ToolStripRenderMode.Professional;
		this.toolStrip1.Renderer = new System.Windows.Forms.ToolStripProfessionalRenderer(new AppToolStripColorTable());
		// 240 değil 290: öğeler (Taşı 30 + Kapat 40 + 3 ayraç 18 + Menü 50 + Araçlar 55 +
		// "↻ Uygula" 83 = 276 px) 240'a sığmıyordu ve ToolStrip sığmayanı sessizce taşma (»)
		// menüsüne atıyor - sığmayan da hep sonuncu, yani Uygula'ydı. Buton eklenirken
		// (e334fb4) çubuk genişletilmemiş; sonraki iki commit onun rengini ve yazısını
		// düzeltmeye çalışmış, çünkü çubukta hiç görünmediği fark edilmemiş.
		// 290, 276'nın üstünde ~13 px pay bırakır. Buraya yeni bir öğe eklerken bu bütçeyi
		// kontrol et: toplam DisplayRectangle.Width'i geçerse sonuncu öğe yine kaybolur.
		this.toolStrip1.Size = new System.Drawing.Size(290, 35);
		this.toolStrip1.TabIndex = 0;
		this.toolStripButtonDrag.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		this.toolStripButtonDrag.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
		this.toolStripButtonDrag.Name = "toolStripButtonDrag";
		this.toolStripButtonDrag.Size = new System.Drawing.Size(30, 32);
		this.toolStripButtonDrag.Text = "Taşı";
		this.toolStripButtonDrag.ToolTipText = "Formu Taşı";
		this.toolStripButtonDrag.MouseDown += new System.Windows.Forms.MouseEventHandler(toolStripButtonDrag_MouseDown);
		this.toolStripButtonDrag.MouseMove += new System.Windows.Forms.MouseEventHandler(toolStripButtonDrag_MouseMove);
		this.toolStripButtonDrag.MouseUp += new System.Windows.Forms.MouseEventHandler(toolStripButtonDrag_MouseUp);
		this.toolStripButtonClose.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		this.toolStripButtonClose.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
		this.toolStripButtonClose.Name = "toolStripButtonClose";
		this.toolStripButtonClose.Size = new System.Drawing.Size(39, 32);
		this.toolStripButtonClose.Text = "Kapat";
		this.toolStripButtonClose.ToolTipText = "Programı Kapat";
		this.toolStripButtonClose.Click += new System.EventHandler(toolStripButtonClose_Click);
		this.toolStripSeparator1.Name = "toolStripSeparator1";
		this.toolStripSeparator1.Size = new System.Drawing.Size(6, 35);
		this.toolStripDropDownButtonForms.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		this.toolStripDropDownButtonForms.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[6] { this.toolStripButtonMacro, this.toolStripSplitButton1, this.toolStripButtonClient, this.toolStripButtonLogs, this.toolStripButtonTemplates, this.toolStripButtonStatus });
		this.toolStripDropDownButtonForms.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
		this.toolStripDropDownButtonForms.Name = "toolStripDropDownButtonForms";
		this.toolStripDropDownButtonForms.Size = new System.Drawing.Size(50, 32);
		// Metindeki "▼" kaldırıldı: ToolStripDropDownButton zaten kendi açılır okunu çiziyor
		// (ShowDropDownArrow varsayılan true), yani ekranda iki ok yan yana duruyordu. Çıkarmak
		// hem o tekrarı siliyor hem de 12 px kazandırıyor.
		this.toolStripDropDownButtonForms.Text = "Menü";
		this.toolStripButtonMacro.Name = "toolStripButtonMacro";
		this.toolStripButtonMacro.Size = new System.Drawing.Size(180, 22);
		this.toolStripButtonMacro.Text = "Makro";
		this.toolStripButtonMacro.Click += new System.EventHandler(toolStripButtonMacro_Click);
		this.toolStripSplitButton1.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[2] { this.seceneklerToolStripMenuItem, this.ayarlarToolStripMenuItem });
		this.toolStripSplitButton1.Name = "toolStripSplitButton1";
		this.toolStripSplitButton1.Size = new System.Drawing.Size(180, 22);
		this.toolStripSplitButton1.Text = "Ekran Yakalama";
		this.seceneklerToolStripMenuItem.Name = "seceneklerToolStripMenuItem";
		this.seceneklerToolStripMenuItem.Size = new System.Drawing.Size(126, 22);
		this.seceneklerToolStripMenuItem.Text = "Seçenekler";
		this.seceneklerToolStripMenuItem.Click += new System.EventHandler(seceneklerToolStripMenuItem_Click);
		this.ayarlarToolStripMenuItem.Name = "ayarlarToolStripMenuItem";
		this.ayarlarToolStripMenuItem.Size = new System.Drawing.Size(126, 22);
		this.ayarlarToolStripMenuItem.Text = "Ayarlar";
		this.ayarlarToolStripMenuItem.Click += new System.EventHandler(ayarlarToolStripMenuItem_Click);
		this.toolStripButtonClient.Name = "toolStripButtonClient";
		this.toolStripButtonClient.Size = new System.Drawing.Size(180, 22);
		this.toolStripButtonClient.Text = "Client";
		this.toolStripButtonClient.Click += new System.EventHandler(toolStripButtonClient_Click);
		this.toolStripButtonLogs.Name = "toolStripButtonLogs";
		this.toolStripButtonLogs.Size = new System.Drawing.Size(180, 22);
		this.toolStripButtonLogs.Text = "Loglar";
		this.toolStripButtonLogs.Click += new System.EventHandler(toolStripButtonLogs_Click);
		this.toolStripButtonTemplates.Name = "toolStripButtonTemplates";
		this.toolStripButtonTemplates.Size = new System.Drawing.Size(180, 22);
		this.toolStripButtonTemplates.Text = "Şablonlar";
		this.toolStripButtonTemplates.Click += new System.EventHandler(toolStripButtonTemplates_Click);
		this.toolStripButtonStatus.Name = "toolStripButtonStatus";
		this.toolStripButtonStatus.Size = new System.Drawing.Size(180, 22);
		this.toolStripButtonStatus.Text = "Durum";
		this.toolStripButtonStatus.Click += new System.EventHandler(toolStripButtonStatus_Click);
		this.toolStripSeparator2.Name = "toolStripSeparator2";
		this.toolStripSeparator2.Size = new System.Drawing.Size(6, 35);
		this.toolStripDropDownButtonTools.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		this.toolStripDropDownButtonTools.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[2] { this.toolStripMenuItemCheckForUpdates, this.toolStripMenuItemShell });
		this.toolStripDropDownButtonTools.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
		this.toolStripDropDownButtonTools.Name = "toolStripDropDownButtonTools";
		this.toolStripDropDownButtonTools.Size = new System.Drawing.Size(55, 32);
		// Bkz. toolStripDropDownButtonForms - ok zaten çiziliyor.
		this.toolStripDropDownButtonTools.Text = "Araçlar";
		this.toolStripMenuItemCheckForUpdates.Name = "toolStripMenuItemCheckForUpdates";
		this.toolStripMenuItemCheckForUpdates.Size = new System.Drawing.Size(192, 22);
		this.toolStripMenuItemCheckForUpdates.Text = "Güncellemeleri Kontrol Et";
		this.toolStripMenuItemCheckForUpdates.Click += new System.EventHandler(toolStripButtonCheckForUpdates_Click);
		this.toolStripMenuItemShell.Name = "toolStripMenuItemShell";
		this.toolStripMenuItemShell.Size = new System.Drawing.Size(192, 22);
		this.toolStripMenuItemShell.Text = "Yeni Arayüz (önizleme)";
		this.toolStripMenuItemShell.Click += new System.EventHandler(toolStripMenuItemShell_Click);
		this.lblVersion.BackColor = System.Drawing.Color.FromArgb(30, 30, 35);
		this.lblVersion.Font = new System.Drawing.Font("Segoe UI", 7.5f, System.Drawing.FontStyle.Bold);
		this.lblVersion.ForeColor = System.Drawing.Color.FromArgb(120, 210, 230);
		this.lblVersion.Location = new System.Drawing.Point(0, 35);
		this.lblVersion.Name = "lblVersion";
		this.lblVersion.Size = new System.Drawing.Size(290, 16);
		this.lblVersion.TabIndex = 1;
		this.lblVersion.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.lblVersion.Text = "v" + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
		this.lblLicenseStatus = new System.Windows.Forms.Label();
		this.lblLicenseStatus.BackColor = System.Drawing.Color.FromArgb(30, 30, 35);
		this.lblLicenseStatus.Font = new System.Drawing.Font("Segoe UI", 7.5f, System.Drawing.FontStyle.Bold);
		this.lblLicenseStatus.ForeColor = LicenseCore.LicenseGate.GetStatusColor();
		this.lblLicenseStatus.Location = new System.Drawing.Point(0, 51);
		this.lblLicenseStatus.Name = "lblLicenseStatus";
		this.lblLicenseStatus.Size = new System.Drawing.Size(290, 16);
		this.lblLicenseStatus.TabIndex = 2;
		this.lblLicenseStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this.lblLicenseStatus.Text = LicenseCore.LicenseGate.GetStatusText();
		base.AutoScaleDimensions = new System.Drawing.SizeF(6f, 13f);
		base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		this.BackColor = System.Drawing.Color.FromArgb(30, 30, 35);
		base.ClientSize = new System.Drawing.Size(290, 67);
		base.ControlBox = false;
		base.Controls.Add(this.lblLicenseStatus);
		base.Controls.Add(this.lblVersion);
		base.Controls.Add(this.toolStrip1);
		this.Font = new System.Drawing.Font("Segoe UI", 8f);
		this.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
		base.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
		try
		{
			base.Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName);
		}
		catch
		{
		}
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.Name = "Form1";
		base.ShowIcon = true;
		this.Text = "EVOX.Console v" + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
		base.TopMost = true;
		base.FormClosing += new System.Windows.Forms.FormClosingEventHandler(Form1_FormClosing);
		base.Shown += new System.EventHandler(Form1_Shown);
		this.toolStrip1.ResumeLayout(false);
		this.toolStrip1.PerformLayout();
		base.ResumeLayout(false);
	}
}
