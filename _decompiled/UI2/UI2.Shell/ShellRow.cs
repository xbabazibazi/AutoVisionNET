using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Bir kartın içindeki tek satır: solda ikon kutusu, ortada başlık (+ isteğe bağlı alt satır),
/// sağda kontroller (toggle, dişli, tuş atama, sayı kutusu…).
///
/// Kontroller <see cref="AddAccessory"/> ile sağdan sola diziliyor, yani ekleme sırası okuma
/// sırasının tersi: önce en sağdakini ekle. Toggle her zaman en sağda durduğu için panellerin
/// hepsinde aynı yerde oluyor; operatör aradığı anahtarı aynı sütunda buluyor.
/// </summary>
public class ShellRow : Control
{
	private const int EdgePad = 11;
	private const int IconSize = 22;
	private const int IconGap = 10;
	private const int AccessoryGap = 8;
	private const int SingleLineHeight = 38;
	private const int TwoLineHeight = 48;
	/// <summary>Ayar satırının sola bıraktığı girinti - üstündeki servisin ikonuyla hizalanır.</summary>
	private const int NestIndent = 16;

	private readonly List<Control> _accessories = new List<Control>();

	private string _iconGlyph = string.Empty;
	private string _title = string.Empty;
	private string _subtitle;
	private bool _active;
	private bool _nested;

	public ShellRow()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		BackColor = ShellTheme.Card;
		Height = SingleLineHeight;
	}

	/// <summary>İkon kutusundaki tek karakter. Boşsa kutu hiç çizilmez ve metin sola kayar.</summary>
	public string IconGlyph
	{
		get => _iconGlyph;
		set { _iconGlyph = value ?? string.Empty; Invalidate(); }
	}

	public string Title
	{
		get => _title;
		set { _title = value ?? string.Empty; Invalidate(); }
	}

	/// <summary>Başlığın altındaki açıklama. Satır yüksekliğini kendiliğinden büyütür.</summary>
	public string Subtitle
	{
		get => _subtitle;
		set
		{
			_subtitle = value;
			Height = string.IsNullOrEmpty(_subtitle) ? SingleLineHeight : TwoLineHeight;
			PerformLayout();
			Invalidate();
		}
	}

	/// <summary>
	/// Bir servisin ayarı olan satır: dolu zemin yerine girintili, kesikli çerçeveli çizilir.
	/// Böylece "bu bir servis değil, üstündekinin ayarı" ilişkisi hizalamadan okunuyor; maketteki
	/// katlanır ayar bölmesinin karşılığı.
	/// </summary>
	public bool Nested
	{
		get => _nested;
		set { _nested = value; Invalidate(); }
	}

	/// <summary>
	/// Satırın bir aç/kapa anahtarı var mı. Kart rozeti "kaç servis açık" sayarken buna bakıyor:
	/// eşik kutusu taşıyan ayar satırları servis değil, sayıma girmemeli.
	/// </summary>
	public bool HasToggle
	{
		get
		{
			foreach (Control accessory in _accessories)
			{
				if (accessory is PillToggle)
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>Servis açıkken satır vurgulanır - durum yalnızca toggle'dan değil satırdan da okunur.</summary>
	public bool Active
	{
		get => _active;
		set { _active = value; Invalidate(); }
	}

	/// <summary>Sağ uca bir kontrol ekler. İlk eklenen en sağda durur.</summary>
	public void AddAccessory(Control control)
	{
		if (control == null)
		{
			return;
		}
		_accessories.Add(control);
		Controls.Add(control);
		PerformLayout();
	}

	/// <summary>
	/// Bir toggle ekler ve <see cref="Active"/>'i ona bağlar, böylece her çağıran aynı iki satırı
	/// tekrar yazmak zorunda kalmaz.
	/// </summary>
	public PillToggle AddToggle(bool initial, EventHandler onChanged = null)
	{
		PillToggle toggle = new PillToggle();
		toggle.SetCheckedSilently(initial);
		Active = initial;
		toggle.CheckedChanged += delegate(object s, EventArgs e)
		{
			Active = toggle.Checked;
			onChanged?.Invoke(s, e);
		};
		AddAccessory(toggle);
		return toggle;
	}

	protected override void OnLayout(LayoutEventArgs e)
	{
		int right = Width - EdgePad - (_nested ? NestIndent / 2 : 0);
		foreach (Control accessory in _accessories)
		{
			accessory.Left = right - accessory.Width;
			accessory.Top = (Height - accessory.Height) / 2;
			right = accessory.Left - AccessoryGap;
		}
		base.OnLayout(e);
	}

	/// <summary>Metin için kalan genişlik - en soldaki aksesuarın soluna kadar.</summary>
	private int TextRight()
	{
		int right = Width - EdgePad - (_nested ? NestIndent / 2 : 0);
		foreach (Control accessory in _accessories)
		{
			right = Math.Min(right, accessory.Left - AccessoryGap);
		}
		return right;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.BackdropOf(this));
		ShellTheme.Smooth(g);

		if (_nested)
		{
			// Girinti + kesikli çerçeve: üstündeki servise ait olduğunu söylüyor.
			RectangleF inset = new RectangleF(NestIndent + 0.5f, 0.5f, Width - NestIndent - 1f, Height - 1f);
			using System.Drawing.Drawing2D.GraphicsPath path = ShellTheme.RoundedRect(inset, 7f);
			if (path.PointCount > 0)
			{
				using (SolidBrush brush = new SolidBrush(ShellTheme.Window))
				{
					g.FillPath(brush, path);
				}
				using Pen pen = new Pen(ShellTheme.Line, 1f)
				{
					DashStyle = System.Drawing.Drawing2D.DashStyle.Dash
				};
				g.DrawPath(pen, path);
			}
		}
		else
		{
			RectangleF bounds = new RectangleF(0f, 0f, Width, Height);
			Color fill = _active ? ShellTheme.Mix(ShellTheme.Row, ShellTheme.Accent, 0.07f) : ShellTheme.Row;
			Color? border = _active ? (Color?)ShellTheme.Mix(ShellTheme.Row, ShellTheme.Accent, 0.32f) : null;
			ShellTheme.FillRounded(g, bounds, 7f, fill, border);
		}

		int textLeft = EdgePad + (_nested ? NestIndent : 0);
		if (_iconGlyph.Length > 0 && !_nested)
		{
			RectangleF icon = new RectangleF(EdgePad, (Height - IconSize) / 2f, IconSize, IconSize);
			ShellTheme.FillRounded(g, icon, 6f,
				_active ? ShellTheme.AccentGhost : ShellTheme.RowHi);
			TextRenderer.DrawText(g, _iconGlyph, ShellTheme.FontGlyph,
				Rectangle.Round(icon), _active ? ShellTheme.Accent : ShellTheme.InkDim,
				TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
			textLeft = EdgePad + IconSize + IconGap;
		}

		int textWidth = Math.Max(0, TextRight() - textLeft);
		const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
			| TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

		if (string.IsNullOrEmpty(_subtitle))
		{
			TextRenderer.DrawText(g, _title, ShellTheme.FontBody,
				new Rectangle(textLeft, 0, textWidth, Height), ShellTheme.Ink, flags);
		}
		else
		{
			int half = Height / 2;
			TextRenderer.DrawText(g, _title, ShellTheme.FontBody,
				new Rectangle(textLeft, 6, textWidth, half - 2), ShellTheme.Ink, flags);
			TextRenderer.DrawText(g, _subtitle, ShellTheme.FontSmall,
				new Rectangle(textLeft, half - 2, textWidth, half - 4), ShellTheme.InkFaint, flags);
		}
	}
}
