using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Yeni arayüzün kabuğu: kendi başlık çubuğu, kimlik/lisans satırı, araç çubuğu, sekme şeridi ve
/// sekmelere bağlı sayfa alanı.
///
/// Sayfalar <see cref="AddPage"/> ile ekleniyor ve herhangi bir <see cref="Control"/> kabul
/// ediyor - mevcut <c>UI2.ScreenCapture.UserControls</c> / <c>UI2.Macro.UserControls</c>
/// kontrolleri olduğu gibi buraya girecek. Kabuk onların içine karışmıyor, yalnızca barındırıyor;
/// içerikleri tek tek yeni tema ile boyanabilsin diye bu iki iş kasten ayrıldı.
///
/// Pencere çerçevesiz (<see cref="FormBorderStyle.None"/>): başlık çubuğunun koyu temaya
/// uyması başka türlü mümkün değil, Windows onu kendi renkleriyle çiziyor. Çerçeve kaybolunca
/// taşıma ve yeniden boyutlandırma da elde kalıyor - ikisi de aşağıda <see cref="WndProc"/>
/// üzerinden geri veriliyor.
/// </summary>
public class ShellWindow : Form
{
	// ── pencere mesajları: çerçevesiz formda taşıma/boyutlandırma için ──
	private const int WM_NCHITTEST = 0x84;
	private const int HTCLIENT = 1;
	private const int HTLEFT = 10;
	private const int HTRIGHT = 11;
	private const int HTTOP = 12;
	private const int HTTOPLEFT = 13;
	private const int HTTOPRIGHT = 14;
	private const int HTBOTTOM = 15;
	private const int HTBOTTOMLEFT = 16;
	private const int HTBOTTOMRIGHT = 17;

	/// <summary>Kenarların kaç piksellik şeridi yeniden boyutlandırma tutamağı sayılır.</summary>
	private const int ResizeMargin = 6;

	private const int TitleBarHeight = 38;
	private const int IdentityHeight = 52;
	private const int ToolbarHeight = 48;

	private readonly Panel _titleBar = new Panel();
	private readonly Panel _identity = new Panel();
	private readonly Panel _toolbar = new Panel();
	private readonly ShellTabStrip _tabs = new ShellTabStrip();
	private readonly Panel _pageHost = new Panel();

	private readonly List<Control> _pages = new List<Control>();

	private readonly ShellIconButton _minimize = new ShellIconButton { Glyph = "─", Toggleable = false, Size = new Size(34, 24) };
	private readonly ShellIconButton _maximize = new ShellIconButton { Glyph = "▢", Toggleable = false, Size = new Size(34, 24) };
	private readonly ShellIconButton _close = new ShellIconButton { Glyph = "✕", Toggleable = false, DangerHover = true, Size = new Size(34, 24) };

	private readonly PillToggle _topMost = new PillToggle();

	private string _versionText = "v0.0.0";
	private string _profileText = "—";
	private string _licenseText = "—";
	private Color _licenseColor = ShellTheme.Accent;

	/// <summary>
	/// Küçültme düğmesine basıldı. Bağlanan yoksa pencere sıradan şekilde simge durumuna küçülür.
	/// Gerçek entegrasyonda buraya Form1 bağlanacak: kabuk gizlenip bugünkü 290x67 çubuk öne
	/// çıkacak - operatörün alışkın olduğu şey o.
	/// </summary>
	public event EventHandler CollapseRequested;

	/// <summary>Araç çubuğundaki "Uygula" düğmesi.</summary>
	public event EventHandler ApplyRequested;

	public ShellWindow()
	{
		FormBorderStyle = FormBorderStyle.None;
		BackColor = ShellTheme.Window;
		ForeColor = ShellTheme.Ink;
		Font = ShellTheme.FontBody;
		MinimumSize = new Size(620, 420);
		ClientSize = new Size(900, 640);
		StartPosition = FormStartPosition.CenterScreen;
		KeyPreview = true;
		DoubleBuffered = true;

		BuildTitleBar();
		BuildIdentity();
		BuildToolbar();
		BuildTabs();
		BuildPageHost();

		// Ekleme sırası dock yığınını belirliyor: en son eklenen en üstte durur, bu yüzden
		// doldurulacak sayfa alanı ilk, başlık çubuğu son eklenmeli.
		Controls.Add(_pageHost);
		Controls.Add(_tabs);
		Controls.Add(_toolbar);
		Controls.Add(_identity);
		Controls.Add(_titleBar);
	}

	// ─────────────────────────────── genel API ───────────────────────────────

	/// <summary>Başlık çubuğunda ve kimlik rozetinde görünen sürüm.</summary>
	public string VersionText
	{
		get => _versionText;
		set { _versionText = value ?? string.Empty; _identity.Invalidate(); }
	}

	/// <summary>Kimlik satırının ortasındaki seçili karakter/profil.</summary>
	public string ProfileText
	{
		get => _profileText;
		set { _profileText = value ?? string.Empty; _identity.Invalidate(); }
	}

	/// <summary>Sağ üstteki lisans durumu. Renk <c>LicenseGate.GetStatusColor()</c>'dan gelmeli.</summary>
	public void SetLicense(string text, Color color)
	{
		_licenseText = text ?? string.Empty;
		_licenseColor = color;
		_identity.Invalidate();
	}

	public bool AlwaysOnTop
	{
		get => TopMost;
		set { TopMost = value; _topMost.SetCheckedSilently(value); }
	}

	/// <summary>
	/// Bir sekme ve ona bağlı sayfa ekler. İçerik herhangi bir kontrol olabilir; kabuk onu
	/// <see cref="DockStyle.Fill"/> ile yerleştirir ve yalnızca sekmesi seçiliyken gösterir.
	/// </summary>
	public void AddPage(string title, Control content)
	{
		if (content == null)
		{
			return;
		}
		content.Dock = DockStyle.Fill;
		content.Visible = (_pages.Count == 0);
		_pages.Add(content);
		_pageHost.Controls.Add(content);

		List<string> titles = new List<string>(_tabs.Tabs) { title };
		int previous = _tabs.SelectedIndex;
		_tabs.SetTabs(titles.ToArray());
		if (previous > 0)
		{
			_tabs.SelectedIndex = previous;
		}
		ShowPage(_tabs.SelectedIndex);
	}

	// ─────────────────────────────── kurulum ───────────────────────────────

	private void BuildTitleBar()
	{
		_titleBar.Dock = DockStyle.Top;
		_titleBar.Height = TitleBarHeight;
		_titleBar.BackColor = ShellTheme.Window;
		_titleBar.Paint += PaintTitleBar;
		// Başlık çubuğunun boş alanı pencereyi taşır; çerçeve olmadığı için başka tutamak yok.
		_titleBar.MouseDown += BeginDrag;
		_titleBar.DoubleClick += delegate { ToggleMaximize(); };

		_minimize.Click += delegate
		{
			if (CollapseRequested != null)
			{
				CollapseRequested(this, EventArgs.Empty);
			}
			else
			{
				WindowState = FormWindowState.Minimized;
			}
		};
		_maximize.Click += delegate { ToggleMaximize(); };
		_close.Click += delegate { Close(); };

		_titleBar.Controls.Add(_minimize);
		_titleBar.Controls.Add(_maximize);
		_titleBar.Controls.Add(_close);
		_titleBar.Resize += delegate { LayoutTitleButtons(); };
		LayoutTitleButtons();
	}

	private void LayoutTitleButtons()
	{
		int y = (TitleBarHeight - _close.Height) / 2;
		int x = _titleBar.ClientSize.Width - 10 - _close.Width;
		_close.SetBounds(x, y, _close.Width, _close.Height);
		x -= _maximize.Width + 2;
		_maximize.SetBounds(x, y, _maximize.Width, _maximize.Height);
		x -= _minimize.Width + 2;
		_minimize.SetBounds(x, y, _minimize.Width, _minimize.Height);
	}

	private void PaintTitleBar(object sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.Window);
		ShellTheme.Smooth(g);

		RectangleF mark = new RectangleF(14f, (TitleBarHeight - 16) / 2f, 16f, 16f);
		ShellTheme.FillRounded(g, mark, 4f, ShellTheme.Accent);

		TextRenderer.DrawText(g, "EVOX.Console", ShellTheme.FontTab,
			new Rectangle(38, 0, 240, TitleBarHeight), ShellTheme.InkDim,
			TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

		using Pen pen = new Pen(ShellTheme.LineSoft, 1f);
		g.DrawLine(pen, 0, TitleBarHeight - 1, _titleBar.Width, TitleBarHeight - 1);
	}

	private void BuildIdentity()
	{
		_identity.Dock = DockStyle.Top;
		_identity.Height = IdentityHeight;
		_identity.BackColor = ShellTheme.Window;
		_identity.Paint += PaintIdentity;
		_identity.MouseDown += BeginDrag;
	}

	private void PaintIdentity(object sender, PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.Window);
		ShellTheme.Smooth(g);

		int top = 9;
		int height = IdentityHeight - 18;

		// sürüm rozeti
		Size versionSize = TextRenderer.MeasureText(_versionText, ShellTheme.FontTab);
		int versionWidth = versionSize.Width + 46;
		RectangleF versionBox = new RectangleF(14f, top, versionWidth, height);
		ShellTheme.FillRounded(g, versionBox, 7f, ShellTheme.Card, ShellTheme.Line);
		ShellTheme.FillRounded(g, new RectangleF(24f, top + (height - 18) / 2f, 18f, 18f), 5f, ShellTheme.Accent);
		TextRenderer.DrawText(g, "E", ShellTheme.FontTiny,
			new Rectangle(24, top, 18, height), ShellTheme.AccentInk,
			TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		TextRenderer.DrawText(g, _versionText, ShellTheme.FontTab,
			new Rectangle(48, top, versionSize.Width + 4, height), ShellTheme.Ink,
			TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

		// lisans (sağda)
		Size licenseSize = TextRenderer.MeasureText(_licenseText, ShellTheme.FontTab);
		int licenseRight = _identity.ClientSize.Width - 14;
		TextRenderer.DrawText(g, "KALAN SÜRE", ShellTheme.FontTiny,
			new Rectangle(licenseRight - 160, top - 1, 160, height / 2), ShellTheme.InkFaint,
			TextFormatFlags.Right | TextFormatFlags.Bottom);
		TextRenderer.DrawText(g, _licenseText, ShellTheme.FontTab,
			new Rectangle(licenseRight - 160, top + height / 2 - 2, 160, height / 2 + 2), _licenseColor,
			TextFormatFlags.Right | TextFormatFlags.Top);

		// profil (ortada, kalan boşluğu doldurur)
		int profileLeft = 14 + versionWidth + 10;
		int profileRight = licenseRight - Math.Max(licenseSize.Width, 90) - 18;
		if (profileRight > profileLeft + 60)
		{
			RectangleF profileBox = new RectangleF(profileLeft, top, profileRight - profileLeft, height);
			ShellTheme.FillRounded(g, profileBox, 7f, ShellTheme.Card, ShellTheme.Line);
			TextRenderer.DrawText(g, _profileText, ShellTheme.FontTab,
				Rectangle.Round(profileBox), ShellTheme.Ink,
				TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
			TextRenderer.DrawText(g, "▼", ShellTheme.FontTiny,
				new Rectangle((int)profileBox.Right - 24, top, 16, height), ShellTheme.InkFaint,
				TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
		}

		using Pen pen = new Pen(ShellTheme.LineSoft, 1f);
		g.DrawLine(pen, 0, IdentityHeight - 1, _identity.Width, IdentityHeight - 1);
	}

	private void BuildToolbar()
	{
		_toolbar.Dock = DockStyle.Top;
		_toolbar.Height = ToolbarHeight;
		_toolbar.BackColor = ShellTheme.Window;
		_toolbar.Paint += delegate(object s, PaintEventArgs e)
		{
			e.Graphics.Clear(ShellTheme.Window);
			using Pen pen = new Pen(ShellTheme.LineSoft, 1f);
			e.Graphics.DrawLine(pen, 0, ToolbarHeight - 1, _toolbar.Width, ToolbarHeight - 1);
		};

		ShellButton apply = new ShellButton { Text = "Uygula", Glyph = "↻", Kind = ShellButtonKind.Primary };
		apply.Click += delegate { ApplyRequested?.Invoke(this, EventArgs.Empty); };

		ShellButton tools = new ShellButton { Text = "Araçlar", Glyph = "⚙" };

		Label topMostLabel = new Label
		{
			Text = "Üstte",
			AutoSize = true,
			ForeColor = ShellTheme.InkDim,
			BackColor = ShellTheme.Window,
			Font = ShellTheme.FontBody
		};
		_topMost.CheckedChanged += delegate { TopMost = _topMost.Checked; };

		_toolbar.Controls.Add(apply);
		_toolbar.Controls.Add(_topMost);
		_toolbar.Controls.Add(topMostLabel);
		_toolbar.Controls.Add(tools);

		void Place(object sender, EventArgs e)
		{
			int y = (ToolbarHeight - apply.Height) / 2;
			apply.Location = new Point(14, y);
			_topMost.Location = new Point(apply.Right + 16, (ToolbarHeight - _topMost.Height) / 2);
			topMostLabel.Location = new Point(_topMost.Right + 8, (ToolbarHeight - topMostLabel.Height) / 2);
			tools.Location = new Point(_toolbar.ClientSize.Width - 14 - tools.Width, y);
		}

		_toolbar.Resize += Place;
		Place(null, EventArgs.Empty);
	}

	private void BuildTabs()
	{
		_tabs.Dock = DockStyle.Top;
		_tabs.ActionGlyph = "▶";
		_tabs.SelectedIndexChanged += delegate { ShowPage(_tabs.SelectedIndex); };
	}

	private void BuildPageHost()
	{
		_pageHost.Dock = DockStyle.Fill;
		_pageHost.BackColor = ShellTheme.Window;
		_pageHost.Padding = new Padding(0);
	}

	private void ShowPage(int index)
	{
		for (int i = 0; i < _pages.Count; i++)
		{
			_pages[i].Visible = (i == index);
		}
	}

	// ─────────────────────── taşıma, boyutlandırma, kenarlık ───────────────────────

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	private const int WM_NCLBUTTONDOWN = 0xA1;
	private const int HTCAPTION = 2;

	/// <summary>
	/// Pencereyi Windows'un kendi taşıma döngüsüne devrediyor. Elle <c>Location</c> güncellemek
	/// yerine böyle yapılıyor: ekran kenarına yapışma ve çoklu monitör davranışı bedavaya geliyor.
	/// </summary>
	private void BeginDrag(object sender, MouseEventArgs e)
	{
		if (e.Button != MouseButtons.Left || WindowState == FormWindowState.Maximized)
		{
			return;
		}
		ReleaseCapture();
		SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
	}

	private void ToggleMaximize()
	{
		WindowState = (WindowState == FormWindowState.Maximized)
			? FormWindowState.Normal
			: FormWindowState.Maximized;
	}

	/// <summary>
	/// Çerçevesiz pencereye yeniden boyutlandırmayı geri veriyor: kenar şeritlerinde imlecin
	/// hangi kenarda olduğunu Windows'a bildiriyoruz, gerisini o hallediyor.
	/// </summary>
	protected override void WndProc(ref Message m)
	{
		base.WndProc(ref m);
		if (m.Msg != WM_NCHITTEST || (int)m.Result != HTCLIENT || WindowState == FormWindowState.Maximized)
		{
			return;
		}

		Point screen = new Point(m.LParam.ToInt32() & 0xFFFF, (m.LParam.ToInt32() >> 16) & 0xFFFF);
		// LParam'ın alt/üst 16 biti işaretli; negatif koordinatlı ikinci monitörde düzeltme gerekir.
		if (screen.X > 32767) { screen.X -= 65536; }
		if (screen.Y > 32767) { screen.Y -= 65536; }
		Point p = PointToClient(screen);

		bool left = p.X <= ResizeMargin;
		bool right = p.X >= ClientSize.Width - ResizeMargin;
		bool top = p.Y <= ResizeMargin;
		bool bottom = p.Y >= ClientSize.Height - ResizeMargin;

		if (top && left) { m.Result = (IntPtr)HTTOPLEFT; }
		else if (top && right) { m.Result = (IntPtr)HTTOPRIGHT; }
		else if (bottom && left) { m.Result = (IntPtr)HTBOTTOMLEFT; }
		else if (bottom && right) { m.Result = (IntPtr)HTBOTTOMRIGHT; }
		else if (left) { m.Result = (IntPtr)HTLEFT; }
		else if (right) { m.Result = (IntPtr)HTRIGHT; }
		else if (top) { m.Result = (IntPtr)HTTOP; }
		else if (bottom) { m.Result = (IntPtr)HTBOTTOM; }
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		// Çerçevesiz pencerenin koyu zemini masaüstüne karışmasın diye ince bir dış hat.
		using Pen pen = new Pen(ShellTheme.Line, 1f);
		e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		Invalidate();
	}
}
