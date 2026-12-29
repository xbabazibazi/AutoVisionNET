using System;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Küçük kare simge düğmesi — maketteki dişli. <see cref="Toggleable"/> açıkken basılı kalır
/// (dişli, satırın altındaki ayar bölmesini açıp kapattığı için durumunu göstermeli).
/// </summary>
public class ShellIconButton : Control
{
	private bool _hover;
	private bool _pressed;
	private bool _on;

	public event EventHandler ToggledChanged;

	public ShellIconButton()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
			| ControlStyles.SupportsTransparentBackColor, true);
		Size = new Size(28, 26);
		Cursor = Cursors.Hand;
		TabStop = true;
		BackColor = Color.Transparent;
	}

	/// <summary>Düğmenin üstündeki karakter, ör. "⚙".</summary>
	public string Glyph { get; set; } = "⚙";

	/// <summary>True ise tıklama basılı/bırakılmış arasında geçiş yapar, değilse sadece tetikler.</summary>
	public bool Toggleable { get; set; } = true;

	/// <summary>
	/// Üzerine gelince kırmızıya döner. Pencere kapatma düğmesi için: yıkıcı eylemin diğer
	/// başlık çubuğu düğmelerinden ayırt edilmesi gerekiyor, yoksa küçült/büyüt ile aynı görünür.
	/// </summary>
	public bool DangerHover { get; set; }

	public bool Toggled
	{
		get => _on;
		set
		{
			if (_on == value)
			{
				return;
			}
			_on = value;
			Invalidate();
			ToggledChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	protected override void OnClick(EventArgs e)
	{
		if (Toggleable)
		{
			Toggled = !_on;
		}
		base.OnClick(e);
	}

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

	protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
	protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
	protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Focus(); Invalidate(); base.OnMouseDown(e); }
	protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
	protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
	protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(ShellTheme.BackdropOf(this));
		ShellTheme.Smooth(g);

		Color fill;
		Color? border;
		Color ink;
		if (DangerHover && _hover)
		{
			fill = _pressed ? ShellTheme.Mix(ShellTheme.Danger, Color.Black, 0.2f) : ShellTheme.Danger;
			border = null;
			ink = Color.White;
		}
		else
		{
			fill = _pressed ? ShellTheme.Line
				: _on ? ShellTheme.AccentGhost
				: ShellTheme.RowHi;
			border = (_on || _hover) ? (Color?)(_on ? ShellTheme.AccentDim : ShellTheme.Line) : null;
			ink = _on ? ShellTheme.Accent : (_hover ? ShellTheme.Ink : ShellTheme.InkDim);
		}

		ShellTheme.FillRounded(g, new RectangleF(0f, 0f, Width, Height), 6f, fill, border);
		TextRenderer.DrawText(g, Glyph, ShellTheme.FontGlyph, new Rectangle(0, 0, Width, Height), ink,
			TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

		if (Focused)
		{
			using Pen pen = new Pen(ShellTheme.Accent, 1f);
			using var path = ShellTheme.RoundedRect(new RectangleF(-1.5f, -1.5f, Width + 2f, Height + 2f), 7f);
			if (path.PointCount > 0)
			{
				g.DrawPath(pen, path);
			}
		}
	}
}
