using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Tek renk/font kaynağı. Buradaki değerler onaylanan arayüz maketinden geliyor.
///
/// Yeşil kasten referans görselin <c>#22c55e</c>'si değil: EVOX'un mevcut kontrollerinde
/// kullanılan <c>(0,153,102)</c> koyu yeşili koyu zeminde okunacak kadar parlatıldı. Yeni kabuk
/// eskisiyle akraba görünsün, iki ayrı uygulama gibi durmasın diye.
///
/// Fontlar burada bir kez üretilip paylaşılıyor. Her <c>OnPaint</c>'te <c>new Font(...)</c>
/// çağırmak saniyede onlarca GDI nesnesi sızdırır; bu kontroller sürekli yeniden çizildiği için
/// fark edilir hale gelir.
/// </summary>
internal static class ShellTheme
{
	// ── zeminler ──
	public static readonly Color Ground = Color.FromArgb(11, 14, 20);
	public static readonly Color Window = Color.FromArgb(16, 20, 28);
	public static readonly Color Card = Color.FromArgb(21, 26, 35);
	public static readonly Color Row = Color.FromArgb(29, 36, 48);
	public static readonly Color RowHi = Color.FromArgb(35, 43, 57);
	public static readonly Color Line = Color.FromArgb(38, 46, 59);
	public static readonly Color LineSoft = Color.FromArgb(30, 37, 49);

	// ── metin ──
	public static readonly Color Ink = Color.FromArgb(228, 232, 239);
	public static readonly Color InkDim = Color.FromArgb(139, 148, 166);
	public static readonly Color InkFaint = Color.FromArgb(93, 102, 121);

	// ── vurgu ve durum ──
	public static readonly Color Accent = Color.FromArgb(18, 189, 126);
	public static readonly Color AccentDim = Color.FromArgb(13, 125, 85);
	public static readonly Color AccentInk = Color.FromArgb(4, 21, 14);
	public static readonly Color AccentGhost = Color.FromArgb(32, 18, 189, 126);
	public static readonly Color Warn = Color.FromArgb(224, 162, 43);
	public static readonly Color Danger = Color.FromArgb(216, 84, 79);

	// ── toggle ──
	public static readonly Color SwitchOff = Color.FromArgb(51, 60, 75);
	public static readonly Color SwitchKnob = Color.FromArgb(174, 182, 196);

	// ── fontlar (bir kez üretilir, paylaşılır) ──
	public static readonly Font FontBody = new Font("Segoe UI", 9f);
	public static readonly Font FontSmall = new Font("Segoe UI", 8.25f);
	public static readonly Font FontTiny = new Font("Segoe UI", 7.5f, FontStyle.Bold);
	public static readonly Font FontCardTitle = AppFonts.Header(11.5f);
	public static readonly Font FontTab = AppFonts.Header(11f);
	public static readonly Font FontKey = new Font("Consolas", 8.5f);
	public static readonly Font FontGlyph = new Font("Segoe UI", 8f);

	/// <summary>
	/// Hap toggle'ın kayma animasyonu. Uzaktan masaüstü veya zayıf makinede kapatılabilsin diye
	/// ayrı: animasyon kapalıyken toggle anında son haline geçer, timer hiç kurulmaz.
	/// </summary>
	public static bool AnimationsEnabled { get; set; } = true;

	/// <summary>Köşeleri yuvarlatılmış dikdörtgen yolu. Çağıran <c>using</c> ile dispose etmeli.</summary>
	public static GraphicsPath RoundedRect(RectangleF r, float radius)
	{
		GraphicsPath path = new GraphicsPath();
		// Sıfır/negatif boyut AddArc'ta bozuk yol üretir; yerleşim daha oturmamışken
		// (ör. ilk OnPaint, Size henüz 0x0) buraya düşülebiliyor.
		if (r.Width <= 0f || r.Height <= 0f)
		{
			return path;
		}
		float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
		if (d <= 0f)
		{
			path.AddRectangle(r);
			return path;
		}
		path.AddArc(r.X, r.Y, d, d, 180f, 90f);
		path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
		path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
		path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
		path.CloseFigure();
		return path;
	}

	/// <summary>Yuvarlatılmış dikdörtgeni doldurur, istenirse 1 px kenarlık çizer.</summary>
	public static void FillRounded(Graphics g, RectangleF r, float radius, Color fill, Color? border = null)
	{
		if (r.Width <= 0f || r.Height <= 0f)
		{
			return;
		}
		// Kenarlık 1 px kalınlıkta ve yolun ortasına çizildiği için yarısı dışarı taşar;
		// yarım piksel içeri çekmezsek sağ/alt kenar kontrolün dışında kalıp kırpılır.
		RectangleF inner = border.HasValue
			? new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f)
			: r;
		using GraphicsPath path = RoundedRect(inner, radius);
		if (path.PointCount == 0)
		{
			return;
		}
		using (SolidBrush brush = new SolidBrush(fill))
		{
			g.FillPath(brush, path);
		}
		if (border.HasValue)
		{
			using Pen pen = new Pen(border.Value, 1f);
			g.DrawPath(pen, path);
		}
	}

	/// <summary>
	/// Yuvarlatılmış bir kontrolün köşelerinde ne görüneceği. WinForms'ta kontrolün kendi şekli
	/// dikdörtgen olduğu için köşeler ebeveynin zeminiyle doldurulur; <c>Region</c> kullanmak
	/// kenarları tırtıklı bırakırdı (bölge kırpması kenar yumuşatma tanımaz).
	/// </summary>
	public static Color BackdropOf(Control control)
	{
		Control parent = control?.Parent;
		return (parent != null) ? parent.BackColor : Window;
	}

	/// <summary>Kenar yumuşatma + alt piksel metin. Her OnPaint'in başında çağrılır.</summary>
	public static void Smooth(Graphics g)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.PixelOffsetMode = PixelOffsetMode.Half;
		g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
	}

	/// <summary>İki rengi karıştırır. <paramref name="amount"/> 0 = a, 1 = b.</summary>
	public static Color Mix(Color a, Color b, float amount)
	{
		amount = Math.Max(0f, Math.Min(1f, amount));
		return Color.FromArgb(
			(int)(a.R + (b.R - a.R) * amount),
			(int)(a.G + (b.G - a.G) * amount),
			(int)(a.B + (b.B - a.B) * amount));
	}
}
