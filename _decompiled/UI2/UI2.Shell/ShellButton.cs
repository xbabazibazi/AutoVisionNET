using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>Düğmenin ağırlığı. <see cref="Primary"/> sayfada bir tane olmalı.</summary>
public enum ShellButtonKind
{
	/// <summary>Kart zemininde duran sıradan düğme.</summary>
	Normal,
	/// <summary>Vurgulu çerçeve - sayfadaki ana eylem (ör. "Uygula").</summary>
	Primary,
	/// <summary>Zeminsiz, yalnızca metin - ikincil eylemler.</summary>
	Quiet
}

/// <summary>
/// Metinli (ve isteğe bağlı simgeli) temalı düğme. Standart <c>Button</c> kullanılmadı: koyu
/// temada <c>FlatStyle.Flat</c> bile odak/çerçeve çizimini sistemden alıyor ve kartların
/// yuvarlatma yarıçapını tutturamıyor.
/// </summary>
public class ShellButton : Control
{
	private const int PadX = 12;
	private const int GlyphGap = 7;

	private bool _hover;
	private bool _pressed;

	public ShellButton()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
			| ControlStyles.SupportsTransparentBackColor, true);
		Height = 30;
		Cursor = Cursors.Hand;
		TabStop = true;
		BackColor = Color.Transparent;
	}

	private string _glyph;

	/// <summary>
	/// Metnin solundaki simge. Boşsa yalnızca metin çizilir.
	///
	/// Set edildiğinde genişlik yeniden hesaplanıyor: nesne başlatıcısında <c>Text</c> çoğunlukla
	/// <c>Glyph</c>'ten önce yazılıyor, o yüzden yalnızca <c>Text</c> setter'ında ölçmek simgeyi
	/// hesaba katmadan dar bir düğme bırakıyordu ("Uygula" yerine "Uyg").
	/// </summary>
	public string Glyph
	{
		get => _glyph;
		set { _glyph = value; AutoFit(); Invalidate(); }
	}

	public ShellButtonKind Kind { get; set; } = ShellButtonKind.Normal;

	public override string Text
	{
		get => base.Text;
		set { base.Text = value; AutoFit(); Invalidate(); }
	}

	/// <summary>Genişliği içeriğe göre ayarlar - metin değişince düğme kırpılmasın diye.</summary>
	public void AutoFit()
	{
		int width = PadX * 2 + TextRenderer.MeasureText(Text ?? string.Empty, ShellTheme.FontBody).Width;
		if (!string.IsNullOrEmpty(Glyph))
		{
			width += TextRenderer.MeasureText(Glyph, ShellTheme.FontGlyph).Width + GlyphGap;
		}
		Width = width;
	}

	protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
	protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
	protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Focus(); Invalidate(); base.OnMouseDown(e); }
	protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
	protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
	protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

	protected override bool IsInputKey(Keys keyData)
	{
		return keyData == Keys.Space || keyData == Keys.Enter || base.IsInputKey(keyData);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
		{
			OnClick(EventArgs.Empty);
			e.Handled = true;
		}
		base.OnKeyDown(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.BackdropOf(this));
		ShellTheme.Smooth(g);

		bool primary = Kind == ShellButtonKind.Primary;
		bool quiet = Kind == ShellButtonKind.Quiet;

		Color fill = _pressed ? ShellTheme.Line
			: _hover ? (primary ? ShellTheme.AccentGhost : ShellTheme.RowHi)
			: (quiet ? Color.Transparent : ShellTheme.Card);
		Color? border = quiet && !_hover ? (Color?)null
			: (primary ? ShellTheme.AccentDim : ShellTheme.Line);
		Color ink = primary ? ShellTheme.Accent : (_hover ? ShellTheme.Ink : ShellTheme.InkDim);

		RectangleF bounds = new RectangleF(0f, 0f, Width, Height);
		if (fill != Color.Transparent || border.HasValue)
		{
			ShellTheme.FillRounded(g, bounds, 7f, fill, border);
		}

		int x = PadX;
		if (!string.IsNullOrEmpty(Glyph))
		{
			Size glyphSize = TextRenderer.MeasureText(Glyph, ShellTheme.FontGlyph);
			TextRenderer.DrawText(g, Glyph, ShellTheme.FontGlyph,
				new Rectangle(x, 0, glyphSize.Width, Height), ink,
				TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
			x += glyphSize.Width + GlyphGap;
		}

		TextRenderer.DrawText(g, Text, ShellTheme.FontBody,
			new Rectangle(x, 0, Math.Max(0, Width - x - PadX), Height), ink,
			TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

		if (Focused)
		{
			using Pen pen = new Pen(ShellTheme.Accent, 1f);
			using var path = ShellTheme.RoundedRect(new RectangleF(-1.5f, -1.5f, Width + 2f, Height + 2f), 8f);
			if (path.PointCount > 0)
			{
				g.DrawPath(pen, path);
			}
		}
	}
}
