using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace UI2.Shell;

/// <summary>
/// Sekme şeridi: seçili sekmenin altında vurgu çizgisi, sağ uçta isteğe bağlı eylem düğmesi
/// (maketteki yeşil ▶).
///
/// <c>TabControl</c> kullanılmadı: onun sekme başlıkları Windows tarafından çiziliyor ve koyu
/// temada yeniden boyanması ancak <c>DrawMode.OwnerDrawFixed</c> + sayfa alanını gizleme
/// hilesiyle mümkün. Sayfaların kendisini zaten kabuk yönetiyor, geriye kalan tek iş başlıkları
/// çizmek - onu da doğrudan yapmak daha az kod.
/// </summary>
public class ShellTabStrip : Control
{
	private const int TabPadX = 13;
	private const int UnderlineInset = 10;
	private const int ActionSize = 28;
	private const int ActionGap = 10;

	private readonly List<string> _tabs = new List<string>();
	private readonly List<Rectangle> _bounds = new List<Rectangle>();

	private int _selectedIndex = -1;
	private int _hoverIndex = -1;
	private bool _actionHover;

	public event EventHandler SelectedIndexChanged;

	/// <summary>Sağ uçtaki düğmeye tıklandı. <see cref="ActionGlyph"/> boşken hiç tetiklenmez.</summary>
	public event EventHandler ActionClicked;

	public ShellTabStrip()
	{
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
			| ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
		BackColor = ShellTheme.Window;
		Height = 40;
	}

	/// <summary>Sağ uçtaki eylem düğmesinin simgesi. Boş bırakılırsa düğme çizilmez.</summary>
	public string ActionGlyph { get; set; }

	public string ActionTooltip { get; set; }

	public IReadOnlyList<string> Tabs => _tabs;

	public int SelectedIndex
	{
		get => _selectedIndex;
		set
		{
			if (value < -1 || value >= _tabs.Count || _selectedIndex == value)
			{
				return;
			}
			_selectedIndex = value;
			Invalidate();
			SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	public string SelectedTab => (_selectedIndex >= 0 && _selectedIndex < _tabs.Count) ? _tabs[_selectedIndex] : null;

	public void SetTabs(params string[] names)
	{
		_tabs.Clear();
		if (names != null)
		{
			_tabs.AddRange(names);
		}
		_selectedIndex = (_tabs.Count > 0) ? 0 : -1;
		MeasureTabs();
		Invalidate();
	}

	/// <summary>
	/// Sekme dikdörtgenlerini bir kez ölçer. Her <c>OnPaint</c>'te ölçmek, isabet testinin de
	/// aynı ölçümü tekrarlamasını gerektirirdi; ikisinin ayrışması sekmenin yanlış yerden
	/// tıklanması demek olurdu.
	/// </summary>
	private void MeasureTabs()
	{
		_bounds.Clear();
		int x = TabPadX;
		foreach (string tab in _tabs)
		{
			int w = TextRenderer.MeasureText(tab, ShellTheme.FontTab).Width + TabPadX * 2;
			_bounds.Add(new Rectangle(x, 0, w, Height));
			x += w;
		}
	}

	private Rectangle ActionBounds()
	{
		if (string.IsNullOrEmpty(ActionGlyph))
		{
			return Rectangle.Empty;
		}
		return new Rectangle(Width - ActionGap - ActionSize, (Height - ActionSize) / 2, ActionSize, ActionSize);
	}

	protected override void OnResize(EventArgs e)
	{
		MeasureTabs();
		base.OnResize(e);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		int hit = HitTest(e.Location);
		bool actionHit = ActionBounds().Contains(e.Location);
		if (hit != _hoverIndex || actionHit != _actionHover)
		{
			_hoverIndex = hit;
			_actionHover = actionHit;
			Cursor = (hit >= 0 || actionHit) ? Cursors.Hand : Cursors.Default;
			Invalidate();
		}
		base.OnMouseMove(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		_hoverIndex = -1;
		_actionHover = false;
		Cursor = Cursors.Default;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (ActionBounds().Contains(e.Location))
		{
			ActionClicked?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			int hit = HitTest(e.Location);
			if (hit >= 0)
			{
				SelectedIndex = hit;
			}
		}
		base.OnMouseDown(e);
	}

	private int HitTest(Point point)
	{
		for (int i = 0; i < _bounds.Count; i++)
		{
			if (_bounds[i].Contains(point))
			{
				return i;
			}
		}
		return -1;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics g = e.Graphics;
		g.Clear(BackColor);
		ShellTheme.Smooth(g);

		// Şeridin altındaki ayırıcı; seçili sekmenin vurgusu bunun üstüne biniyor.
		using (Pen pen = new Pen(ShellTheme.Line, 1f))
		{
			g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
		}

		for (int i = 0; i < _tabs.Count; i++)
		{
			Rectangle r = _bounds[i];
			bool selected = (i == _selectedIndex);
			Color color = selected ? ShellTheme.Ink
				: (i == _hoverIndex) ? ShellTheme.InkDim
				: ShellTheme.InkFaint;

			TextRenderer.DrawText(g, _tabs[i], ShellTheme.FontTab, r, color,
				TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

			if (selected)
			{
				using SolidBrush brush = new SolidBrush(ShellTheme.Accent);
				g.FillRectangle(brush, r.X + UnderlineInset, Height - 2,
					Math.Max(0, r.Width - UnderlineInset * 2), 2);
			}
		}

		Rectangle action = ActionBounds();
		if (!action.IsEmpty)
		{
			Color fill = _actionHover ? ShellTheme.Mix(ShellTheme.Accent, Color.White, 0.12f) : ShellTheme.Accent;
			ShellTheme.FillRounded(g, action, 7f, fill);
			TextRenderer.DrawText(g, ActionGlyph, ShellTheme.FontGlyph, action, ShellTheme.AccentInk,
				TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		}
	}
}
