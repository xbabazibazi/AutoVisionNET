using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Yuvarlatılmış kart: üstte ikon + başlık + sağda sayaç rozeti, altında satırlar.
///
/// Yükseklik içeriğe göre kendisi hesaplanıyor, <c>AutoSize</c> kullanılmıyor. Panel'in AutoSize'ı
/// docklanmış çocuklarla birlikte öngörülemez davranıyor (ölçüm sırasına göre bir kare geç
/// büyüyor, kenarlık yarım kalıyor); burada satır sayısı az ve dizilim basit olduğu için yüksekliği
/// doğrudan toplamak hem daha ucuz hem de her zaman doğru.
/// </summary>
public class ShellCard : Panel
{
	private const int HeaderHeight = 38;
	private const int SidePad = 13;
	private const int BottomPad = 11;
	private const int RowGap = 7;
	private const int IconSize = 20;

	private readonly List<Control> _rows = new List<Control>();

	private string _iconGlyph = string.Empty;
	private string _title = string.Empty;
	private string _badge;

	public ShellCard()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		BackColor = ShellTheme.Window;
		Height = HeaderHeight + BottomPad;
	}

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

	/// <summary>Sağ üstteki küçük yazı, ör. "3 / 4 açık". Boşsa hiç çizilmez.</summary>
	public string Badge
	{
		get => _badge;
		set { _badge = value; Invalidate(); }
	}

	public void AddRow(Control row)
	{
		if (row == null)
		{
			return;
		}
		_rows.Add(row);
		Controls.Add(row);
		RelayoutRows();
	}

	/// <summary>
	/// Kaç satırın açık olduğunu sayıp rozete yazar. <see cref="ShellRow.Active"/> taşımayan
	/// satırlar (ör. ayar bölmeleri) sayıma girmez.
	/// </summary>
	public void RefreshBadge(string suffix = "açık")
	{
		int total = 0;
		int on = 0;
		foreach (Control row in _rows)
		{
			// Yalnızca gerçekten bir servisi temsil eden satırlar sayılır: anahtarı olmayan
			// (eşik kutusu taşıyan) ayar satırları ve o an gizli olanlar sayıma girmez - yoksa
			// iki anahtarlı bir kart "2 / 3 açık" diye yanlış rapor eder.
			if (row is ShellRow shellRow && shellRow.HasToggle && shellRow.Visible)
			{
				total++;
				if (shellRow.Active)
				{
					on++;
				}
			}
		}
		Badge = (total == 0) ? null : $"{on} / {total} {suffix}";
	}

	private void RelayoutRows()
	{
		int y = HeaderHeight;
		int width = Math.Max(0, Width - SidePad * 2);
		foreach (Control row in _rows)
		{
			if (!row.Visible)
			{
				continue;
			}
			row.SetBounds(SidePad, y, width, row.Height);
			y += row.Height + RowGap;
		}
		if (_rows.Count > 0)
		{
			y -= RowGap;
		}
		int wanted = y + BottomPad;
		if (Height != wanted)
		{
			Height = wanted;
		}
	}

	protected override void OnLayout(LayoutEventArgs levent)
	{
		RelayoutRows();
		base.OnLayout(levent);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.BackdropOf(this));
		ShellTheme.Smooth(g);

		ShellTheme.FillRounded(g, new RectangleF(0f, 0f, Width, Height), 10f,
			ShellTheme.Card, ShellTheme.Line);

		int textLeft = SidePad;
		if (_iconGlyph.Length > 0)
		{
			RectangleF icon = new RectangleF(SidePad, (HeaderHeight - IconSize) / 2f, IconSize, IconSize);
			ShellTheme.FillRounded(g, icon, 5f, ShellTheme.RowHi);
			TextRenderer.DrawText(g, _iconGlyph, ShellTheme.FontGlyph, Rectangle.Round(icon),
				ShellTheme.InkDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
			textLeft = SidePad + IconSize + 9;
		}

		Size badgeSize = Size.Empty;
		if (!string.IsNullOrEmpty(_badge))
		{
			badgeSize = TextRenderer.MeasureText(_badge, ShellTheme.FontTiny);
			TextRenderer.DrawText(g, _badge, ShellTheme.FontTiny,
				new Rectangle(Width - SidePad - badgeSize.Width, 0, badgeSize.Width, HeaderHeight),
				ShellTheme.InkFaint, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
		}

		int titleWidth = Math.Max(0, Width - SidePad - textLeft - (badgeSize.Width > 0 ? badgeSize.Width + 10 : 0));
		TextRenderer.DrawText(g, _title, ShellTheme.FontCardTitle,
			new Rectangle(textLeft, 0, titleWidth, HeaderHeight), ShellTheme.Ink,
			TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
	}
}
